namespace MeetYourPassword.Desktop.Services;

/// <summary>Puts a password on the clipboard for a limited time.</summary>
public interface ISecretClipboard
{
    /// <returns><c>false</c> when another program is holding the clipboard.</returns>
    bool TryCopy(string secret, TimeSpan lifetime);

    /// <summary>Clears the clipboard if it still holds the copied password.</summary>
    void Clear();
}
