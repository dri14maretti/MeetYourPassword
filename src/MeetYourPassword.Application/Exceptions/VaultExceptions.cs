namespace MeetYourPassword.Application.Exceptions;

/// <summary>
/// The secret could not be decrypted. A wrong key and altered data cannot be told apart,
/// because no key check value is stored.
/// </summary>
public sealed class WrongKeyException() : Exception("The key is wrong or the stored data was altered.");

public sealed class EntryNotFoundException() : Exception("The entry no longer exists.");

public sealed class TipNotFoundException() : Exception("The tip no longer exists.");

public sealed class FolderNotFoundException() : Exception("The folder no longer exists.");

public sealed class VaultStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);
