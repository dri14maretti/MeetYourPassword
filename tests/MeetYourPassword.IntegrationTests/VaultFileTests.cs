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
    public async Task InitializeAsync_VaultFromVersion1_KeepsPasswordsAndAddsTips()
    {
        // The table exactly as version 1.0.0 created it. Never update this copy.
        const string version1Table = """
            CREATE TABLE password_entries (
                id TEXT NOT NULL PRIMARY KEY, description TEXT NOT NULL, format_version INTEGER NOT NULL,
                kdf_memory_kib INTEGER NOT NULL, kdf_iterations INTEGER NOT NULL, kdf_parallelism INTEGER NOT NULL,
                salt BLOB NOT NULL, nonce BLOB NOT NULL, tag BLOB NOT NULL, cipher_text BLOB NOT NULL,
                created_at_utc TEXT NOT NULL, updated_at_utc TEXT NOT NULL) STRICT;
            """;
        var entry = await (await OpenAsync()).CreateAsync(new CreatePasswordEntryDto("Gmail", Password, Key));
        await ExecuteSqlAsync($"""
            ALTER TABLE password_entries RENAME TO current;
            {version1Table}
            INSERT INTO password_entries SELECT * FROM current;
            DROP TABLE current;
            DROP TABLE tips;
            PRAGMA user_version = 1;
            """);

        var upgraded = await OpenAsync();

        Assert.Equal(entry, Assert.Single(await upgraded.ListAsync()));
        Assert.Equal(Password, await upgraded.RevealAsync(entry.Id, Key));
        Assert.Empty(await upgraded.ListTipsAsync());
        await upgraded.CreateTipAsync("Bancos", "uma dica");
        Assert.Single(await (await OpenAsync()).ListTipsAsync());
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
                "cipher_text", "created_at_utc", "description", "format_version", "id", "kdf_iterations",
                "kdf_memory_kib", "kdf_parallelism", "nonce", "salt", "tag", "updated_at_utc",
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

        await service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail 2", Key, "nova-senha", "nova-chave"));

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
