using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Application.Services;

public sealed class PasswordVaultService(
    IPasswordEntryRepository repository,
    IFolderRepository folders,
    ITipRepository tips,
    ISecretCipher cipher,
    TimeProvider timeProvider) : IPasswordVaultService
{
    private const int PreviewByteCount = 48;

    public async Task<IReadOnlyList<PasswordEntryDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var entries = await repository.ListAsync(cancellationToken);
        return [.. entries.Select(ToDto)];
    }

    public async Task<PasswordEntryDto> CreateAsync(
        CreatePasswordEntryDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var description = PasswordEntry.NormalizeDescription(request.Description);
        SecretRules.EnsureValidPassword(request.Password);
        SecretRules.EnsureValidNewKey(request.Key);
        await EnsureFolderExistsAsync(request.FolderId, cancellationToken);

        var id = Guid.NewGuid();
        var secret = await Task.Run(() => cipher.Encrypt(id, request.Password, request.Key), cancellationToken);
        var entry = new PasswordEntry(id, description, secret, request.FolderId, UtcNow());

        await repository.AddAsync(entry, cancellationToken);
        return ToDto(entry);
    }

    public async Task<string> RevealAsync(Guid id, string key, CancellationToken cancellationToken = default)
    {
        SecretRules.EnsureKeyProvided(key);
        var entry = await GetAsync(id, cancellationToken);
        return await Task.Run(() => cipher.Decrypt(entry.Id, entry.Secret, key), cancellationToken);
    }

    public async Task<PasswordEntryDto> UpdateAsync(
        UpdatePasswordEntryDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var changesPassword = !string.IsNullOrEmpty(request.NewPassword);
        var changesKey = !string.IsNullOrEmpty(request.NewKey);
        var description = PasswordEntry.NormalizeDescription(request.Description);

        if (changesPassword)
        {
            SecretRules.EnsureValidPassword(request.NewPassword);
        }

        if (changesKey)
        {
            SecretRules.EnsureValidNewKey(request.NewKey);
        }

        if (changesPassword || changesKey)
        {
            SecretRules.EnsureKeyProvided(request.CurrentKey);
        }

        var entry = await GetAsync(request.Id, cancellationToken);
        await EnsureFolderExistsAsync(request.FolderId, cancellationToken);

        if (changesPassword || changesKey)
        {
            var currentKey = request.CurrentKey!;
            var secret = await Task.Run(
                () =>
                {
                    // Decrypting first proves the current key is right, even when the password is being replaced.
                    var currentPassword = cipher.Decrypt(entry.Id, entry.Secret, currentKey);
                    return cipher.Encrypt(
                        entry.Id,
                        changesPassword ? request.NewPassword! : currentPassword,
                        changesKey ? request.NewKey! : currentKey);
                },
                cancellationToken);

            entry.ReplaceSecret(secret, UtcNow());
        }

        entry.Rename(description, UtcNow());
        entry.MoveTo(request.FolderId, UtcNow());

        if (!await repository.UpdateAsync(entry, cancellationToken))
        {
            throw new EntryNotFoundException();
        }

        return ToDto(entry);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await repository.DeleteAsync(id, cancellationToken))
        {
            throw new EntryNotFoundException();
        }
    }

    public async Task<IReadOnlyList<FolderDto>> ListFoldersAsync(CancellationToken cancellationToken = default)
    {
        var all = await folders.ListAsync(cancellationToken);
        return [.. all.Select(ToDto)];
    }

    public async Task<FolderDto> CreateFolderAsync(string name, CancellationToken cancellationToken = default)
    {
        var folder = new Folder(Guid.NewGuid(), name);
        EnsureNameIsFree(folder, await folders.ListAsync(cancellationToken));
        await folders.AddAsync(folder, cancellationToken);
        return ToDto(folder);
    }

    public async Task<FolderDto> RenameFolderAsync(FolderDto folder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(folder);
        var all = await folders.ListAsync(cancellationToken);
        var stored = all.FirstOrDefault(candidate => candidate.Id == folder.Id) ?? throw new FolderNotFoundException();
        stored.Rename(folder.Name);
        EnsureNameIsFree(stored, all);

        if (!await folders.UpdateAsync(stored, cancellationToken))
        {
            throw new FolderNotFoundException();
        }

        return ToDto(stored);
    }

    public async Task DeleteFolderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await folders.DeleteAsync(id, cancellationToken))
        {
            throw new FolderNotFoundException();
        }
    }

    public async Task<IReadOnlyList<TipDto>> ListTipsAsync(CancellationToken cancellationToken = default)
    {
        var all = await tips.ListAsync(cancellationToken);
        return [.. all.Select(ToDto)];
    }

    public async Task<TipDto> CreateTipAsync(
        string description,
        string text,
        CancellationToken cancellationToken = default)
    {
        var tip = new Tip(Guid.NewGuid(), description, text);
        await tips.AddAsync(tip, cancellationToken);
        return ToDto(tip);
    }

    public async Task<TipDto> UpdateTipAsync(TipDto tip, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tip);
        var stored = await tips.FindAsync(tip.Id, cancellationToken) ?? throw new TipNotFoundException();
        stored.Revise(tip.Description, tip.Text);

        if (!await tips.UpdateAsync(stored, cancellationToken))
        {
            throw new TipNotFoundException();
        }

        return ToDto(stored);
    }

    public async Task DeleteTipAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await tips.DeleteAsync(id, cancellationToken))
        {
            throw new TipNotFoundException();
        }
    }

    private async Task<PasswordEntry> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.FindAsync(id, cancellationToken) ?? throw new EntryNotFoundException();

    private async Task EnsureFolderExistsAsync(Guid? folderId, CancellationToken cancellationToken)
    {
        if (folderId is not null && (await folders.ListAsync(cancellationToken)).All(folder => folder.Id != folderId))
        {
            throw new FolderNotFoundException();
        }
    }

    private static void EnsureNameIsFree(Folder folder, IEnumerable<Folder> all)
    {
        if (all.Any(folder.ConflictsWith))
        {
            throw new VaultRuleException(VaultRule.FolderNameTaken);
        }
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static FolderDto ToDto(Folder folder) => new(folder.Id, folder.Name);

    private static TipDto ToDto(Tip tip) => new(tip.Id, tip.Description, tip.Text);

    private static PasswordEntryDto ToDto(PasswordEntry entry)
    {
        var cipherText = entry.Secret.CipherText;
        var preview = Convert.ToBase64String(cipherText[..Math.Min(PreviewByteCount, cipherText.Length)]);
        return new PasswordEntryDto(
            entry.Id, entry.Description, entry.FolderId, preview, entry.CreatedAtUtc, entry.UpdatedAtUtc);
    }
}
