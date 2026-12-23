namespace MeetYourPassword.Domain;

/// <summary>
/// An encrypted password with everything needed to decrypt it except the user's key.
/// There is deliberately no key, key hash or key check value here.
/// </summary>
public sealed class EncryptedSecret
{
    public const int SaltSize = 16;
    public const int NonceSize = 12;
    public const int TagSize = 16;

    private readonly byte[] _salt;
    private readonly byte[] _nonce;
    private readonly byte[] _tag;
    private readonly byte[] _cipherText;

    public int FormatVersion { get; }

    public KeyDerivationSettings KeyDerivation { get; }

    public ReadOnlySpan<byte> Salt => _salt;

    public ReadOnlySpan<byte> Nonce => _nonce;

    public ReadOnlySpan<byte> Tag => _tag;

    public ReadOnlySpan<byte> CipherText => _cipherText;

    public EncryptedSecret(
        int formatVersion,
        KeyDerivationSettings keyDerivation,
        ReadOnlySpan<byte> salt,
        ReadOnlySpan<byte> nonce,
        ReadOnlySpan<byte> tag,
        ReadOnlySpan<byte> cipherText)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(formatVersion, 1);
        ArgumentNullException.ThrowIfNull(keyDerivation);
        EnsureSize(salt, SaltSize, nameof(salt));
        EnsureSize(nonce, NonceSize, nameof(nonce));
        EnsureSize(tag, TagSize, nameof(tag));

        if (cipherText.IsEmpty)
        {
            throw new ArgumentException("Cipher text cannot be empty.", nameof(cipherText));
        }

        FormatVersion = formatVersion;
        KeyDerivation = keyDerivation;
        _salt = salt.ToArray();
        _nonce = nonce.ToArray();
        _tag = tag.ToArray();
        _cipherText = cipherText.ToArray();
    }

    private static void EnsureSize(ReadOnlySpan<byte> value, int size, string paramName)
    {
        if (value.Length != size)
        {
            throw new ArgumentException($"Value must be exactly {size} bytes.", paramName);
        }
    }
}
