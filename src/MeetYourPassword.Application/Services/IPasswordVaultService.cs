using MeetYourPassword.Application.Dtos;

namespace MeetYourPassword.Application.Services;

/// <summary>Every use case of the application. Front ends depend on this and nothing deeper.</summary>
public interface IPasswordVaultService
{
    Task<IReadOnlyList<PasswordEntryDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<PasswordEntryDto> CreateAsync(CreatePasswordEntryDto request, CancellationToken cancellationToken = default);

    /// <summary>Decrypts one password. The caller must drop the result as soon as possible.</summary>
    Task<string> RevealAsync(Guid id, string key, CancellationToken cancellationToken = default);

    Task<PasswordEntryDto> UpdateAsync(UpdatePasswordEntryDto request, CancellationToken cancellationToken = default);

    /// <summary>Deletes an entry. No key is asked for, so an entry whose key was forgotten can be removed.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FolderDto>> ListFoldersAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a folder. Its name is stored readable, and the front end must say so.</summary>
    Task<FolderDto> CreateFolderAsync(string name, CancellationToken cancellationToken = default);

    Task<FolderDto> RenameFolderAsync(FolderDto folder, CancellationToken cancellationToken = default);

    /// <summary>Deletes only the folder. Its entries stay in the vault, in no folder.</summary>
    Task DeleteFolderAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TipDto>> ListTipsAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves a tip, stored readable. The front end must warn the user not to write a key in it.</summary>
    Task<TipDto> CreateTipAsync(string description, string text, CancellationToken cancellationToken = default);

    Task<TipDto> UpdateTipAsync(TipDto tip, CancellationToken cancellationToken = default);

    Task DeleteTipAsync(Guid id, CancellationToken cancellationToken = default);
}
