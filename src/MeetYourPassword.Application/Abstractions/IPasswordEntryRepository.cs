using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Application.Abstractions;

/// <summary>Stores entries. Every method throws <see cref="VaultStorageException"/> when storage fails.</summary>
public interface IPasswordEntryRepository
{
    Task<IReadOnlyList<PasswordEntry>> ListAsync(CancellationToken cancellationToken = default);

    Task<PasswordEntry?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(PasswordEntry entry, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> when the entry no longer exists.</returns>
    Task<bool> UpdateAsync(PasswordEntry entry, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> when the entry no longer exists.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
