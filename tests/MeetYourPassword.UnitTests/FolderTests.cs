using MeetYourPassword.Domain;

namespace MeetYourPassword.UnitTests;

public sealed class FolderTests
{
    [Theory]
    [InlineData("", VaultRule.FolderNameRequired)]
    [InlineData("  ", VaultRule.FolderNameRequired)]
    public void Constructor_BlankName_BreaksRule(string name, VaultRule expected) =>
        AssertRule(expected, () => new Folder(Guid.NewGuid(), name));

    [Fact]
    public void Constructor_AtAndOverTheLimit_AcceptsThenBreaksRule()
    {
        var name = new string('a', 60);

        Assert.Equal(name, new Folder(Guid.NewGuid(), $" {name} ").Name);
        AssertRule(VaultRule.FolderNameTooLong, () => new Folder(Guid.NewGuid(), name + "a"));
    }

    [Fact]
    public void Constructor_EmptyId_Throws() =>
        Assert.Throws<ArgumentException>(() => new Folder(Guid.Empty, "Bancos"));

    [Fact]
    public void Rename_InvalidName_ChangesNothing()
    {
        var folder = new Folder(Guid.NewGuid(), "Bancos");

        AssertRule(VaultRule.FolderNameRequired, () => folder.Rename(" "));

        Assert.Equal("Bancos", folder.Name);
    }

    private static void AssertRule(VaultRule expected, Action action) =>
        Assert.Equal(expected, Assert.Throws<VaultRuleException>(action).Rule);
}
