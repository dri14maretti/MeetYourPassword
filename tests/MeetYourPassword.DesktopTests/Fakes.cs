using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Application.Services;
using MeetYourPassword.Desktop.Services;

namespace MeetYourPassword.DesktopTests;

/// <summary>Keeps everything readable in memory. Encryption is covered by the other suites.</summary>
internal sealed class FakeVault : IPasswordVaultService
{
    private readonly Dictionary<Guid, (PasswordEntryDto Entry, string Password, string Key)> _items = [];
    private readonly Dictionary<Guid, FolderDto> _folders = [];
    private readonly Dictionary<Guid, TipDto> _tips = [];

    /// <summary>When set, RevealAsync waits for it, like a slow key derivation.</summary>
    public TaskCompletionSource? RevealGate { get; set; }

    /// <summary>The same for CreateAsync.</summary>
    public TaskCompletionSource? CreateGate { get; set; }

    /// <summary>When set, UpdateAsync fails with it.</summary>
    public Exception? UpdateError { get; set; }

    public int UpdateCount { get; private set; }

    public PasswordEntryDto Add(string description, string password, string key, Guid? folderId = null)
    {
        var entry = new PasswordEntryDto(Guid.NewGuid(), description, folderId, "AAAA", DateTime.UtcNow, DateTime.UtcNow);
        _items[entry.Id] = (entry, password, key);
        return entry;
    }

    public Task<IReadOnlyList<PasswordEntryDto>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PasswordEntryDto>>([.. _items.Values.Select(item => item.Entry)]);

    public async Task<PasswordEntryDto> CreateAsync(CreatePasswordEntryDto request, CancellationToken cancellationToken = default)
    {
        if (CreateGate is not null)
        {
            await CreateGate.Task;
        }

        return Add(request.Description, request.Password, request.Key, request.FolderId);
    }

    public async Task<string> RevealAsync(Guid id, string key, CancellationToken cancellationToken = default)
    {
        if (RevealGate is not null)
        {
            await RevealGate.Task;
        }

        return _items[id].Key == key ? _items[id].Password : throw new WrongKeyException();
    }

    public Task<PasswordEntryDto> UpdateAsync(UpdatePasswordEntryDto request, CancellationToken cancellationToken = default)
    {
        if (UpdateError is not null)
        {
            throw UpdateError;
        }

        UpdateCount++;
        var item = _items[request.Id];
        var entry = item.Entry with { Description = request.Description, FolderId = request.FolderId };
        _items[request.Id] = item with { Entry = entry };
        return Task.FromResult(entry);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _items.Remove(id);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<FolderDto>> ListFoldersAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FolderDto>>([.. _folders.Values]);

    public Task<FolderDto> CreateFolderAsync(string name, CancellationToken cancellationToken = default) =>
        RenameFolderAsync(new FolderDto(Guid.NewGuid(), name), cancellationToken);

    public Task<FolderDto> RenameFolderAsync(FolderDto folder, CancellationToken cancellationToken = default)
    {
        _folders[folder.Id] = folder;
        return Task.FromResult(folder);
    }

    public Task DeleteFolderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _folders.Remove(id);

        foreach (var (entryId, item) in _items.Where(pair => pair.Value.Entry.FolderId == id).ToList())
        {
            _items[entryId] = item with { Entry = item.Entry with { FolderId = null } };
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TipDto>> ListTipsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TipDto>>([.. _tips.Values]);

    public Task<TipDto> CreateTipAsync(string description, string text, CancellationToken cancellationToken = default) =>
        UpdateTipAsync(new TipDto(Guid.NewGuid(), description, text), cancellationToken);

    public Task<TipDto> UpdateTipAsync(TipDto tip, CancellationToken cancellationToken = default)
    {
        _tips[tip.Id] = tip;
        return Task.FromResult(tip);
    }

    public Task DeleteTipAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _tips.Remove(id);
        return Task.CompletedTask;
    }
}

internal sealed class FakeTheme : ITheme
{
    public bool IsDark { get; private set; }

    public void SetDark(bool isDark) => IsDark = isDark;
}

internal sealed class FakeClipboard : ISecretClipboard
{
    public string? Content { get; private set; }

    public TimeSpan? Lifetime { get; private set; }

    public bool TryCopy(string secret, TimeSpan lifetime)
    {
        (Content, Lifetime) = (secret, lifetime);
        return true;
    }

    public void Clear() => Content = null;
}
