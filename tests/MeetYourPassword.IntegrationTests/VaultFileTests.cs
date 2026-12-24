using System.Text;
using MeetYourPassword.Application;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Application.Services;
using MeetYourPassword.Infrastructure;
using MeetYourPassword.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace MeetYourPassword.IntegrationTests;

/// <summary>Runs the real service, cipher and SQLite against a disposable vault file.</summary>
public sealed class VaultFileTests : IDisposable
{
    private const string Password = "S3nha-Unica-Do-Teste";
    private const string Key = "Chave-Unica-Do-Teste";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"myp-tests-{Guid.NewGuid():N}");

    private string VaultPath => Path.Combine(_directory, "vault.db");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task Vault_ReopenedByNewProcess_StillRevealsPassword()
    {
        var created = await (await OpenAsync()).CreateAsync(new CreatePasswordEntryDto("Conta do café", Password, Key));

        var reopened = await OpenAsync();

        Assert.Equal(created, Assert.Single(await reopened.ListAsync()));
        Assert.Equal(Password, await reopened.RevealAsync(created.Id, Key));
        await Assert.ThrowsAsync<WrongKeyException>(() => reopened.RevealAsync(created.Id, "outra-chave"));
    }

    [Fact]
    public async Task VaultFile_AfterCreate_ContainsNeitherPasswordNorKey()
    {
        var service = await OpenAsync();
        await service.CreateAsync(new CreatePasswordEntryDto("Descricao-Visivel", Password, Key));

        var bytes = await File.ReadAllBytesAsync(VaultPath);

        Assert.True(Contains(bytes, "Descricao-Visivel", Encoding.UTF8), "Sanity check: the search must find readable text.");
        Assert.False(Contains(bytes, Password, Encoding.UTF8));
        Assert.False(Contains(bytes, Password, Encoding.Unicode));
        Assert.False(Contains(bytes, Key, Encoding.UTF8));
        Assert.False(Contains(bytes, Key, Encoding.Unicode));
    }

    [Fact]
    public async Task Tips_ReopenedByNewProcess_KeepChangesAndEraseDeletedText()
    {
        var service = await OpenAsync();
        var kept = await service.CreateTipAsync("Bancos", "primeira linha\nsegunda linha 🐶");
        var deleted = await service.CreateTipAsync("Outra", "Dica-Apagada");
        kept = await service.UpdateTipAsync(kept with { Description = "Bancos e cartões" });
        await service.DeleteTipAsync(deleted.Id);

        Assert.Equal(kept, Assert.Single(await (await OpenAsync()).ListTipsAsync()));
        Assert.False(Contains(await File.ReadAllBytesAsync(VaultPath), "Dica-Apagada", Encoding.UTF8));
    }

    [Fact]
    public async Task Folders_DeletedAndReopened_KeepPasswordsAndEraseTheName()
    {
        var service = await OpenAsync();
        var kept = await service.CreateFolderAsync("Bancos");
        var deleted = await service.CreateFolderAsync("Pasta-Apagada");
        var stays = await service.CreateAsync(new CreatePasswordEntryDto("Itaú", Password, Key, kept.Id));
        var leaves = await service.CreateAsync(new CreatePasswordEntryDto("Gmail", Password, Key, deleted.Id));

        await service.DeleteFolderAsync(deleted.Id);

        var reopened = await OpenAsync();
        Assert.Equal(kept, Assert.Single(await reopened.ListFoldersAsync()));
        Assert.Equal([stays, leaves with { FolderId = null }], await reopened.ListAsync());
        Assert.Equal(Password, await reopened.RevealAsync(leaves.Id, Key));
        Assert.False(Contains(await File.ReadAllBytesAsync(VaultPath), "Pasta-Apagada", Encoding.UTF8));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task InitializeAsync_VaultFromOlderVersion_KeepsEverythingAndAddsFolders(int version)
    {
        // The tables exactly as versions 1.0.0 and 1.1.0 created them. Never update this copy.
        const string oldEntries = """
            CREATE TABLE password_entries (
                id TEXT NOT NULL PRIMARY KEY, description TEXT NOT NULL, format_version INTEGER NOT NULL,
                kdf_memory_kib INTEGER NOT NULL, kdf_iterations INTEGER NOT NULL, kdf_parallelism INTEGER NOT NULL,
                salt BLOB NOT NULL, nonce BLOB NOT NULL, tag BLOB NOT NULL, cipher_text BLOB NOT NULL,
                created_at_utc TEXT NOT NULL, updated_at_utc TEXT NOT NULL) STRICT;
            """;
        const string oldTips = "CREATE TABLE tips (id TEXT NOT NULL PRIMARY KEY, description TEXT NOT NULL, text TEXT NOT NULL) STRICT;";
        var current = await OpenAsync();
        var entry = await current.CreateAsync(new CreatePasswordEntryDto("Gmail", Password, Key));
        await ExecuteSqlAsync($"""
            ALTER TABLE password_entries RENAME TO current;
            {oldEntries}
            INSERT INTO password_entries
                SELECT id, description, format_version, kdf_memory_kib, kdf_iterations, kdf_parallelism,
                       salt, nonce, tag, cipher_text, created_at_utc, updated_at_utc FROM current;
            DROP TABLE current;
            DROP TABLE folders;
            DROP TABLE tips;
            {(version == 2 ? oldTips + "INSERT INTO tips VALUES ('6f1c2d9e-0000-4000-8000-000000000001', 'Bancos', 'uma dica');" : "")}
            PRAGMA user_version = {version};
            """);

        var upgraded = await OpenAsync();

        Assert.Equal(entry, Assert.Single(await upgraded.ListAsync()));
        Assert.Equal(Password, await upgraded.RevealAsync(entry.Id, Key));
        Assert.Equal(version - 1, (await upgraded.ListTipsAsync()).Count);
        await upgraded.CreateTipAsync("Outra", "outra dica");
        var folder = await upgraded.CreateFolderAsync("Bancos");
        await upgraded.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", folder.Id));

        var reopened = await OpenAsync();
        Assert.Equal(folder.Id, Assert.Single(await reopened.ListAsync()).FolderId);
        Assert.Equal(version, (await reopened.ListTipsAsync()).Count);
        await reopened.DeleteFolderAsync(folder.Id);
        Assert.Null(Assert.Single(await reopened.ListAsync()).FolderId);
    }

    [Fact]
    public async Task Schema_Columns_HaveNoPlaceForAKey()
    {
        await OpenAsync();
        await using var connection = new SqliteConnection($"Data Source={VaultPath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM pragma_table_info('password_entries') ORDER BY name;";
        await using var reader = await command.ExecuteReaderAsync();
        var columns = new List<string>();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        Assert.Equal(
            [
                "cipher_text", "created_at_utc", "description", "folder_id", "format_version", "id",
                "kdf_iterations", "kdf_memory_kib", "kdf_parallelism", "nonce", "salt", "tag", "updated_at_utc",
            ],
            columns);
    }

    [Fact]
    public async Task Schema_Tips_HaveNoLinkToAnEntry()
    {
        await OpenAsync();
        await using var connection = new SqliteConnection($"Data Source={VaultPath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT group_concat(name) FROM pragma_table_info('tips');";

        Assert.Equal("id,description,text", await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task UpdateAsync_NewPasswordAndKey_ReplacesSecretOnDisk()
    {
        var service = await OpenAsync();
        var entry = await service.CreateAsync(new CreatePasswordEntryDto("Gmail", Password, Key));

        await service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail 2", null, Key, "nova-senha", "nova-chave"));

        var reopened = await OpenAsync();
        Assert.Equal("Gmail 2", Assert.Single(await reopened.ListAsync()).Description);
        Assert.Equal("nova-senha", await reopened.RevealAsync(entry.Id, "nova-chave"));
        await Assert.ThrowsAsync<WrongKeyException>(() => reopened.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task DeleteAsync_ErasesDescriptionFromFile()
    {
        var service = await OpenAsync();
        var entry = await service.CreateAsync(new CreatePasswordEntryDto("Descricao-Apagada", Password, Key));

        await service.DeleteAsync(entry.Id);

        Assert.Empty(await service.ListAsync());
        Assert.False(Contains(await File.ReadAllBytesAsync(VaultPath), "Descricao-Apagada", Encoding.UTF8));
    }

    [Fact]
    public async Task InitializeAsync_VaultFromNewerVersion_RefusesToOpen()
    {
        await OpenAsync();
        await ExecuteSqlAsync("PRAGMA user_version = 99;");

        await Assert.ThrowsAsync<VaultStorageException>(OpenAsync);
    }

    [Fact]
    public async Task InitializeAsync_FileIsNotAVault_ThrowsAndLeavesFileAlone()
    {
        Directory.CreateDirectory(_directory);
        var content = new string('x', 4096);
        await File.WriteAllTextAsync(VaultPath, content);

        await Assert.ThrowsAsync<VaultStorageException>(OpenAsync);

        Assert.Equal(content, await File.ReadAllTextAsync(VaultPath));
    }

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={VaultPath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<IPasswordVaultService> OpenAsync()
    {
        var services = new ServiceCollection()
            .AddVaultApplication()
            .AddVaultInfrastructure(VaultPath)
            .BuildServiceProvider();
        await services.GetRequiredService<VaultDatabase>().InitializeAsync();
        return services.GetRequiredService<IPasswordVaultService>();
    }

    private static bool Contains(byte[] haystack, string text, Encoding encoding) =>
        haystack.AsSpan().IndexOf(encoding.GetBytes(text)) >= 0;
}
