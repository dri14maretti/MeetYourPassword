using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Application.Abstractions;

/// <summary>Stores folders. Every method throws <see cref="VaultStorageException"/> when storage fails.</summary>
public interface IFolderRepository
{
    Task<IReadOnlyList<Folder>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Folder folder, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> when the folder no longer exists.</returns>
    Task<bool> UpdateAsync(Folder folder, CancellationToken cancellationToken = default);

    /// <summary>Deletes a folder and, in the same step, leaves its entries without a folder. No entry is deleted.</summary>
    /// <returns><c>false</c> when the folder no longer exists.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
