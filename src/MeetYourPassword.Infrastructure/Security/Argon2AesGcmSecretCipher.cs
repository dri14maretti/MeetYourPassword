using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Infrastructure.Security;

/// <summary>
/// Format 1. The user key goes through Argon2id with a random salt to become a 256-bit key, which encrypts
/// the password with AES-256-GCM. The GCM tag is what rejects a wrong key, so nothing about the key is stored.
/// </summary>
/// <remarks>
/// This format is frozen: entries already saved depend on it. To change anything here, add a new format
/// version and keep reading this one.
/// </remarks>
public sealed class Argon2AesGcmSecretCipher : ISecretCipher
{
    public const int CurrentFormatVersion = 1;

    private const int EncryptionKeySize = 32;
    private const int LengthPrefixSize = sizeof(int);
    private const int PaddingBlockSize = 64;

    // The second recommended option of RFC 9106: 64 MiB, 3 passes, 4 lanes.
    private static readonly KeyDerivationSettings DefaultSettings = new(memoryKiB: 64 * 1024, iterations: 3, parallelism: 4);

    // Fails on invalid text instead of silently replacing characters, which would corrupt the password.
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public EncryptedSecret Encrypt(Guid entryId, string password, string key)
    {
        var salt = RandomNumberGenerator.GetBytes(EncryptedSecret.SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(EncryptedSecret.NonceSize);
        var tag = new byte[EncryptedSecret.TagSize];
        var plainText = Pad(password);
        var encryptionKey = DeriveKey(key, salt, DefaultSettings);

        try
        {
            var cipherText = new byte[plainText.Length];
            using var aes = new AesGcm(encryptionKey, EncryptedSecret.TagSize);
            aes.Encrypt(nonce, plainText, cipherText, tag, AssociatedData(entryId, CurrentFormatVersion, DefaultSettings));
            return new EncryptedSecret(CurrentFormatVersion, DefaultSettings, salt, nonce, tag, cipherText);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encryptionKey);
            CryptographicOperations.ZeroMemory(plainText);
        }
    }

    public string Decrypt(Guid entryId, EncryptedSecret secret, string key)
    {
        ArgumentNullException.ThrowIfNull(secret);

        if (secret.FormatVersion != CurrentFormatVersion)
        {
            throw new VaultStorageException($"Encryption format {secret.FormatVersion} is not supported by this version.");
        }

        var encryptionKey = DeriveKey(key, secret.Salt.ToArray(), secret.KeyDerivation);
        var plainText = new byte[secret.CipherText.Length];

        try
        {
            using var aes = new AesGcm(encryptionKey, EncryptedSecret.TagSize);
            aes.Decrypt(
                secret.Nonce,
                secret.CipherText,
                secret.Tag,
                plainText,
                AssociatedData(entryId, secret.FormatVersion, secret.KeyDerivation));
            return Unpad(plainText);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new WrongKeyException();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encryptionKey);
            CryptographicOperations.ZeroMemory(plainText);
        }
    }

    private static byte[] DeriveKey(string key, byte[] salt, KeyDerivationSettings settings)
    {
        // Accented letters have more than one Unicode form; normalizing makes the same typed key always match.
        var keyBytes = StrictUtf8.GetBytes(key.Normalize(NormalizationForm.FormC));

        try
        {
            using var argon2 = new Argon2id(keyBytes)
            {
                Salt = salt,
                MemorySize = settings.MemoryKiB,
                Iterations = settings.Iterations,
                DegreeOfParallelism = settings.Parallelism,
            };

            return argon2.GetBytes(EncryptionKeySize);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keyBytes);
        }
    }

    /// <summary>Length prefix plus zeros up to a multiple of 64 bytes, so the file does not reveal exact password lengths.</summary>
    private static byte[] Pad(string password)
    {
        var byteCount = StrictUtf8.GetByteCount(password);
        var blockCount = (LengthPrefixSize + byteCount + PaddingBlockSize - 1) / PaddingBlockSize;
        var padded = new byte[blockCount * PaddingBlockSize];
        BinaryPrimitives.WriteInt32LittleEndian(padded, byteCount);
        StrictUtf8.GetBytes(password, padded.AsSpan(LengthPrefixSize));
        return padded;
    }

    private static string Unpad(ReadOnlySpan<byte> padded)
    {
        var byteCount = BinaryPrimitives.ReadInt32LittleEndian(padded);
        return StrictUtf8.GetString(padded.Slice(LengthPrefixSize, byteCount));
    }

    private static byte[] AssociatedData(Guid entryId, int formatVersion, KeyDerivationSettings settings)
    {
        var data = new byte[16 + (4 * sizeof(int))];
        entryId.TryWriteBytes(data);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(16), formatVersion);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(20), settings.MemoryKiB);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(24), settings.Iterations);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(28), settings.Parallelism);
        return data;
    }
}
