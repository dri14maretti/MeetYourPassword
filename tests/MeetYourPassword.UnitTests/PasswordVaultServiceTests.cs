using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Application.Services;
using MeetYourPassword.Domain;
using MeetYourPassword.Infrastructure.Security;
using Microsoft.Extensions.Time.Testing;

namespace MeetYourPassword.UnitTests;

public sealed class PasswordVaultServiceTests
{
    private const string Key = "chave-secreta";

    private readonly InMemoryRepository _repository = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly PasswordVaultService _service;

    public PasswordVaultServiceTests() =>
        _service = new PasswordVaultService(
            _repository, new InMemoryFolderRepository(), new InMemoryTipRepository(), new Argon2AesGcmSecretCipher(), _time);

    [Fact]
    public async Task RevealAsync_RightKey_ReturnsPassword()
    {
        var entry = await CreateAsync();

        Assert.Equal("S3nha!", await _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task RevealAsync_WrongKey_ThrowsWrongKey()
    {
        var entry = await CreateAsync();

        await Assert.ThrowsAsync<WrongKeyException>(() => _service.RevealAsync(entry.Id, "outra-chave"));
    }

    [Fact]
    public async Task RevealAsync_KeyOfAnotherEntry_ThrowsWrongKey()
    {
        var entry = await CreateAsync();
        await _service.CreateAsync(new CreatePasswordEntryDto("Banco", "1234", "chave-do-banco"));

        await Assert.ThrowsAsync<WrongKeyException>(() => _service.RevealAsync(entry.Id, "chave-do-banco"));
    }

    [Fact]
    public async Task CreateAsync_ShortKey_StoresNothing()
    {
        var exception = await Assert.ThrowsAsync<VaultRuleException>(
            () => _service.CreateAsync(new CreatePasswordEntryDto("Gmail", "S3nha!", "curta")));

        Assert.Equal(VaultRule.KeyTooShort, exception.Rule);
        Assert.Empty(await _service.ListAsync());
    }

    [Fact]
    public async Task UpdateAsync_DescriptionOnly_NeedsNoKey()
    {
        var entry = await CreateAsync();
        _time.Advance(TimeSpan.FromMinutes(5));

        var updated = await _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail pessoal", null));

        Assert.Equal("Gmail pessoal", updated.Description);
        Assert.Equal(entry.CreatedAtUtc.AddMinutes(5), updated.UpdatedAtUtc);
        Assert.Equal("S3nha!", await _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_NewPassword_KeepsKey()
    {
        var entry = await CreateAsync();

        await _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", null, Key, NewPassword: "nova"));

        Assert.Equal("nova", await _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_NewKey_KeepsPasswordAndRetiresOldKey()
    {
        var entry = await CreateAsync();

        await _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", null, Key, NewKey: "chave-nova"));

        Assert.Equal("S3nha!", await _service.RevealAsync(entry.Id, "chave-nova"));
        await Assert.ThrowsAsync<WrongKeyException>(() => _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_WrongCurrentKey_ChangesNothing()
    {
        var entry = await CreateAsync();

        await Assert.ThrowsAsync<WrongKeyException>(() => _service.UpdateAsync(
            new UpdatePasswordEntryDto(entry.Id, "Outro nome", null, "chave-errada", NewPassword: "nova")));

        Assert.Equal("Gmail", (await _service.ListAsync()).Single().Description);
        Assert.Equal("S3nha!", await _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_NewPasswordWithoutKey_BreaksKeyRequired()
    {
        var entry = await CreateAsync();

        var exception = await Assert.ThrowsAsync<VaultRuleException>(
            () => _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", null, NewPassword: "nova")));

        Assert.Equal(VaultRule.KeyRequired, exception.Rule);
    }

    [Fact]
    public async Task DeleteAsync_ExistingThenMissing_DeletesThenThrows()
    {
        var entry = await CreateAsync();

        await _service.DeleteAsync(entry.Id);

        Assert.Empty(await _service.ListAsync());
        await Assert.ThrowsAsync<EntryNotFoundException>(() => _service.DeleteAsync(entry.Id));
        await Assert.ThrowsAsync<EntryNotFoundException>(() => _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_FolderOnly_MovesInAndOutWithoutKey()
    {
        var folder = await _service.CreateFolderAsync("Bancos");
        var entry = await CreateAsync();
        Assert.Null(entry.FolderId);

        await _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", folder.Id));
        Assert.Equal(folder.Id, (await _service.ListAsync()).Single().FolderId);

        await _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Gmail", null));
        Assert.Null((await _service.ListAsync()).Single().FolderId);
        Assert.Equal("S3nha!", await _service.RevealAsync(entry.Id, Key));
    }

    [Fact]
    public async Task UpdateAsync_WrongCurrentKey_DoesNotMoveEntry()
    {
        var folder = await _service.CreateFolderAsync("Bancos");
        var entry = await CreateAsync();

        await Assert.ThrowsAsync<WrongKeyException>(() => _service.UpdateAsync(
            new UpdatePasswordEntryDto(entry.Id, "Gmail", folder.Id, "chave-errada", NewPassword: "nova")));

        Assert.Null((await _service.ListAsync()).Single().FolderId);
    }

    [Fact]
    public async Task CreateAndUpdate_MissingFolder_ThrowAndChangeNothing()
    {
        var entry = await CreateAsync();

        await Assert.ThrowsAsync<FolderNotFoundException>(
            () => _service.CreateAsync(new CreatePasswordEntryDto("Banco", "1234", Key, Guid.NewGuid())));
        await Assert.ThrowsAsync<FolderNotFoundException>(
            () => _service.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, "Outro nome", Guid.NewGuid())));

        Assert.Equal(entry, Assert.Single(await _service.ListAsync()));
    }

    [Fact]
    public async Task Folders_CreateRenameDelete_RoundTrip()
    {
        var created = await _service.CreateFolderAsync("  Bancos ");
        Assert.Equal("Bancos", created.Name);

        // Changing only the letter case does not conflict with the folder itself.
        var renamed = await _service.RenameFolderAsync(created with { Name = "BANCOS" });
        Assert.Equal(renamed, Assert.Single(await _service.ListFoldersAsync()));

        await _service.DeleteFolderAsync(created.Id);
        Assert.Empty(await _service.ListFoldersAsync());
        await Assert.ThrowsAsync<FolderNotFoundException>(() => _service.DeleteFolderAsync(created.Id));
        await Assert.ThrowsAsync<FolderNotFoundException>(() => _service.RenameFolderAsync(renamed));
    }

    [Fact]
    public async Task Folders_NameOfAnotherFolder_BreaksRuleAndChangesNothing()
    {
        await _service.CreateFolderAsync("Saúde");
        var other = await _service.CreateFolderAsync("Bancos");

        var onCreate = await Assert.ThrowsAsync<VaultRuleException>(() => _service.CreateFolderAsync(" SAÚDE "));
        var onRename = await Assert.ThrowsAsync<VaultRuleException>(
            () => _service.RenameFolderAsync(other with { Name = "saúde" }));

        Assert.Equal((VaultRule.FolderNameTaken, VaultRule.FolderNameTaken), (onCreate.Rule, onRename.Rule));
        Assert.Equal(["Bancos", "Saúde"], (await _service.ListFoldersAsync()).Select(folder => folder.Name).Order());
    }

    [Fact]
    public async Task Tips_CreateUpdateDelete_RoundTrip()
    {
        var created = await _service.CreateTipAsync("Bancos", "O nome do primeiro cachorro");
        Assert.Equal(created, Assert.Single(await _service.ListTipsAsync()));

        var updated = await _service.UpdateTipAsync(created with { Text = "O nome da primeira gata" });
        Assert.Equal(updated, Assert.Single(await _service.ListTipsAsync()));

        await _service.DeleteTipAsync(created.Id);
        Assert.Empty(await _service.ListTipsAsync());
        await Assert.ThrowsAsync<TipNotFoundException>(() => _service.DeleteTipAsync(created.Id));
        await Assert.ThrowsAsync<TipNotFoundException>(() => _service.UpdateTipAsync(updated));
    }

    [Fact]
    public async Task Entries_CreatedAndRevealed_NeverCreateATip()
    {
        var entry = await CreateAsync();
        await _service.RevealAsync(entry.Id, Key);

        Assert.Empty(await _service.ListTipsAsync());
    }

    [Fact]
    public void ToString_RequestsCarryingSecrets_NeverPrintThem()
    {
        var create = new CreatePasswordEntryDto("Gmail", "S3nha!", Key).ToString();
        var update = new UpdatePasswordEntryDto(Guid.NewGuid(), "Gmail", null, Key, "S3nha!", "chave-nova").ToString();

        Assert.Equal(nameof(CreatePasswordEntryDto), create);
        Assert.Equal(nameof(UpdatePasswordEntryDto), update);
    }

    private Task<PasswordEntryDto> CreateAsync() =>
        _service.CreateAsync(new CreatePasswordEntryDto("Gmail", "S3nha!", Key));

    /// <summary>Taking the entries out of a deleted folder is the database's work, tested with the real one.</summary>
    private sealed class InMemoryFolderRepository : IFolderRepository
    {
        private readonly Dictionary<Guid, string> _names = [];

        public Task<IReadOnlyList<Folder>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Folder>>([.. _names.Select(item => new Folder(item.Key, item.Value))]);

        public Task AddAsync(Folder folder, CancellationToken cancellationToken = default)
        {
            _names.Add(folder.Id, folder.Name);
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(Folder folder, CancellationToken cancellationToken = default)
        {
            var exists = _names.ContainsKey(folder.Id);
            _names[folder.Id] = folder.Name;
            return Task.FromResult(exists);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_names.Remove(id));
    }

    private sealed class InMemoryTipRepository : ITipRepository
    {
        private readonly Dictionary<Guid, Tip> _tips = [];

        public Task<IReadOnlyList<Tip>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Tip>>([.. _tips.Values]);

        public Task<Tip?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tips.GetValueOrDefault(id));

        public Task AddAsync(Tip tip, CancellationToken cancellationToken = default)
        {
            _tips.Add(tip.Id, tip);
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(Tip tip, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tips.ContainsKey(tip.Id));

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tips.Remove(id));
    }

    /// <summary>Hands out copies like a real store, so an unsaved change is never visible.</summary>
    private sealed class InMemoryRepository : IPasswordEntryRepository
    {
        private readonly Dictionary<Guid, PasswordEntry> _entries = [];

        public Task<IReadOnlyList<PasswordEntry>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PasswordEntry>>([.. _entries.Values.Select(Copy)]);

        public Task<PasswordEntry?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_entries.TryGetValue(id, out var entry) ? Copy(entry) : null);

        public Task AddAsync(PasswordEntry entry, CancellationToken cancellationToken = default)
        {
            _entries.Add(entry.Id, Copy(entry));
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(PasswordEntry entry, CancellationToken cancellationToken = default)
        {
            if (!_entries.ContainsKey(entry.Id))
            {
                return Task.FromResult(false);
            }

            _entries[entry.Id] = Copy(entry);
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_entries.Remove(id));

        private static PasswordEntry Copy(PasswordEntry entry) =>
            new(entry.Id, entry.Description, entry.Secret, entry.FolderId, entry.CreatedAtUtc, entry.UpdatedAtUtc);
    }
}
