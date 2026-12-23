using MeetYourPassword.Domain;

namespace MeetYourPassword.UnitTests;

public sealed class DomainTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_ValidInput_TrimsDescription()
    {
        var entry = new PasswordEntry(Guid.NewGuid(), "  Gmail  ", Secret(), null, Now);

        Assert.Equal("Gmail", entry.Description);
        Assert.Equal(Now, entry.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankDescription_BreaksDescriptionRequired(string description) =>
        AssertRule(VaultRule.DescriptionRequired, () => new PasswordEntry(Guid.NewGuid(), description, Secret(), null, Now));

    [Fact]
    public void Constructor_DescriptionOverLimit_BreaksDescriptionTooLong()
    {
        var description = new string('a', PasswordEntry.DescriptionMaxLength + 1);

        AssertRule(VaultRule.DescriptionTooLong, () => new PasswordEntry(Guid.NewGuid(), description, Secret(), null, Now));
    }

    [Fact]
    public void Constructor_EmptyId_Throws() =>
        Assert.Throws<ArgumentException>(() => new PasswordEntry(Guid.Empty, "Gmail", Secret(), null, Now));

    [Fact]
    public void Constructor_LocalTime_Throws() =>
        Assert.Throws<ArgumentException>(
            () => new PasswordEntry(Guid.NewGuid(), "Gmail", Secret(), null, DateTime.SpecifyKind(Now, DateTimeKind.Local)));

    [Fact]
    public void EnsureValidNewKey_SevenCharacters_BreaksKeyTooShort() =>
        AssertRule(VaultRule.KeyTooShort, () => SecretRules.EnsureValidNewKey("1234567"));

    [Fact]
    public void EnsureValidNewKey_EightCharacters_Passes() => SecretRules.EnsureValidNewKey("12345678");

    [Fact]
    public void EnsureKeyProvided_ShortKey_PassesSoOldEntriesStayReadable() => SecretRules.EnsureKeyProvided("1");

    [Theory]
    [InlineData(null)]
    [InlineData("        ")]
    public void EnsureValidNewKey_Blank_BreaksKeyRequired(string? key) =>
        AssertRule(VaultRule.KeyRequired, () => SecretRules.EnsureValidNewKey(key));

    [Fact]
    public void EnsureValidPassword_OutOfRange_BreaksRules()
    {
        AssertRule(VaultRule.PasswordRequired, () => SecretRules.EnsureValidPassword(""));
        AssertRule(
            VaultRule.PasswordTooLong,
            () => SecretRules.EnsureValidPassword(new string('a', SecretRules.PasswordMaxLength + 1)));
    }

    [Theory]
    [InlineData(KeyDerivationSettings.MaxMemoryKiB + 1, 3, 4)]
    [InlineData(65536, 0, 4)]
    [InlineData(65536, KeyDerivationSettings.MaxIterations + 1, 4)]
    [InlineData(65536, 3, 0)]
    [InlineData(31, 3, 4)]
    public void KeyDerivationSettings_OutOfRange_Throws(int memoryKiB, int iterations, int parallelism) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new KeyDerivationSettings(memoryKiB, iterations, parallelism));

    private static void AssertRule(VaultRule expected, Action action) =>
        Assert.Equal(expected, Assert.Throws<VaultRuleException>(action).Rule);

    private static EncryptedSecret Secret() =>
        new(1, new KeyDerivationSettings(65536, 3, 4), new byte[16], new byte[12], new byte[16], new byte[64]);
}
