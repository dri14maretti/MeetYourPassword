using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Application.Abstractions;

/// <summary>Stores tips. Every method throws <see cref="VaultStorageException"/> when storage fails.</summary>
public interface ITipRepository
{
    Task<IReadOnlyList<Tip>> ListAsync(CancellationToken cancellationToken = default);

    Task<Tip?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(Tip tip, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> when the tip no longer exists.</returns>
    Task<bool> UpdateAsync(Tip tip, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> when the tip no longer exists.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
