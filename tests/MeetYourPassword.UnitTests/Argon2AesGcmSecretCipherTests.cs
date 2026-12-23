using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;
using MeetYourPassword.Infrastructure.Security;

namespace MeetYourPassword.UnitTests;

public sealed class Argon2AesGcmSecretCipherTests
{
    private const string Key = "chave-secreta";
    private static readonly Guid EntryId = Guid.Parse("3f2504e0-4f89-41d3-9a0c-0305e82c3301");

    private readonly Argon2AesGcmSecretCipher _cipher = new();

    /// <summary>
    /// The expected bytes came from an independent implementation (Python argon2-cffi and cryptography).
    /// If this fails, the format changed and vaults already saved can no longer be read.
    /// </summary>
    [Fact]
    public void Decrypt_VectorFromIndependentImplementation_ReturnsPassword()
    {
        byte[] salt = [.. Enumerable.Range(0, 16).Select(i => (byte)i)];
        byte[] nonce = [.. Enumerable.Range(100, 12).Select(i => (byte)i)];
        var secret = new EncryptedSecret(
            1,
            new KeyDerivationSettings(65536, 3, 4),
            salt,
            nonce,
            Convert.FromBase64String("uu2us4jxtT8BSKgUUpigaQ=="),
            Convert.FromBase64String("7UhydHempCBL+yYWUL74odLC6RKswdSWpkxoMS3ety+HXBRcAX0/D6RVDXV6Ix2e+5IvHrcClaZOGtoKByhaBQ=="));

        Assert.Equal("S3nha!do café ☕", _cipher.Decrypt(EntryId, secret, "minha-chave-ção"));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("  espaços nas pontas  ")]
    [InlineData("çãõ€漢字🔐")]
    [InlineData("exactly-sixty-bytes-0123456789-0123456789-0123456789-0123456")]
    [InlineData("sixty-one-bytes-long-0123456789-0123456789-0123456789-0123456")]
    public void Decrypt_SameKey_ReturnsExactPassword(string password)
    {
        var secret = _cipher.Encrypt(EntryId, password, Key);

        Assert.Equal(password, _cipher.Decrypt(EntryId, secret, Key));
    }

    [Theory]
    [InlineData("chave-secretA")]
    [InlineData("chave-secreta ")]
    [InlineData("x")]
    public void Decrypt_DifferentKey_ThrowsWrongKey(string wrongKey)
    {
        var secret = _cipher.Encrypt(EntryId, "senha", Key);

        Assert.Throws<WrongKeyException>(() => _cipher.Decrypt(EntryId, secret, wrongKey));
    }

    [Fact]
    public void Decrypt_AccentTypedInAnotherUnicodeForm_ReturnsPassword()
    {
        var secret = _cipher.Encrypt(EntryId, "senha", "coração-azul");

        Assert.Equal("senha", _cipher.Decrypt(EntryId, secret, "coração-azul"));
    }

    [Fact]
    public void Encrypt_SameInputTwice_SharesNothing()
    {
        var first = _cipher.Encrypt(EntryId, "senha", Key);
        var second = _cipher.Encrypt(EntryId, "senha", Key);

        Assert.False(first.Salt.SequenceEqual(second.Salt));
        Assert.False(first.Nonce.SequenceEqual(second.Nonce));
        Assert.False(first.CipherText.SequenceEqual(second.CipherText));
    }

    [Fact]
    public void Encrypt_ShortPasswordsOfDifferentLengths_ProduceSameSize()
    {
        var shortSecret = _cipher.Encrypt(EntryId, "a", Key);
        var longerSecret = _cipher.Encrypt(EntryId, "uma-senha-bem-maior", Key);

        Assert.Equal(shortSecret.CipherText.Length, longerSecret.CipherText.Length);
    }

    [Fact]
    public void Decrypt_SecretMovedToAnotherEntry_ThrowsWrongKey()
    {
        var secret = _cipher.Encrypt(EntryId, "senha", Key);

        Assert.Throws<WrongKeyException>(() => _cipher.Decrypt(Guid.NewGuid(), secret, Key));
    }

    [Fact]
    public void Decrypt_AlteredCipherText_ThrowsWrongKey()
    {
        var secret = _cipher.Encrypt(EntryId, "senha", Key);
        var altered = secret.CipherText.ToArray();
        altered[0] ^= 1;
        var tampered = new EncryptedSecret(
            secret.FormatVersion, secret.KeyDerivation, secret.Salt, secret.Nonce, secret.Tag, altered);

        Assert.Throws<WrongKeyException>(() => _cipher.Decrypt(EntryId, tampered, Key));
    }

    [Fact]
    public void Decrypt_UnknownFormatVersion_ThrowsStorageException()
    {
        var secret = _cipher.Encrypt(EntryId, "senha", Key);
        var future = new EncryptedSecret(
            2, secret.KeyDerivation, secret.Salt, secret.Nonce, secret.Tag, secret.CipherText);

        Assert.Throws<VaultStorageException>(() => _cipher.Decrypt(EntryId, future, Key));
    }

    [Fact]
    public void Encrypt_StoresCostAtOrAboveTheConstitutionMinimum()
    {
        var settings = _cipher.Encrypt(EntryId, "senha", Key).KeyDerivation;

        Assert.True(settings.MemoryKiB >= 65536);
        Assert.True(settings.Iterations >= 3);
    }
}
