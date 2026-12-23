using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Application.Abstractions;

/// <summary>Encrypts and decrypts one password with the key the user typed. Slow on purpose.</summary>
public interface ISecretCipher
{
    /// <param name="entryId">Bound to the result, so a secret cannot be moved to another entry.</param>
    EncryptedSecret Encrypt(Guid entryId, string password, string key);

    /// <exception cref="WrongKeyException">The key is wrong or the stored data was altered.</exception>
    string Decrypt(Guid entryId, EncryptedSecret secret, string key);
}
