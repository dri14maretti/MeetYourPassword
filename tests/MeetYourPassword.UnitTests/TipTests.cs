using MeetYourPassword.Domain;

namespace MeetYourPassword.UnitTests;

public sealed class TipTests
{
    [Fact]
    public void Constructor_ValidInput_TrimsBoth()
    {
        var tip = new Tip(Guid.NewGuid(), "  Bancos ", "  linha 1\nlinha 2 ");

        Assert.Equal(("Bancos", "linha 1\nlinha 2"), (tip.Description, tip.Text));
    }

    [Theory]
    [InlineData(" ", "texto", VaultRule.DescriptionRequired)]
    [InlineData("Bancos", "", VaultRule.TipTextRequired)]
    [InlineData("Bancos", " \n ", VaultRule.TipTextRequired)]
    public void Constructor_BlankValue_BreaksRule(string description, string text, VaultRule expected) =>
        AssertRule(expected, () => new Tip(Guid.NewGuid(), description, text));

    [Fact]
    public void Constructor_AtAndOverTheLimits_AcceptsThenBreaksRules()
    {
        var description = new string('a', 120);
        var text = new string('b', 500);

        _ = new Tip(Guid.NewGuid(), description, text);

        AssertRule(VaultRule.DescriptionTooLong, () => new Tip(Guid.NewGuid(), description + "a", text));
        AssertRule(VaultRule.TipTextTooLong, () => new Tip(Guid.NewGuid(), description, text + "b"));
    }

    [Fact]
    public void Constructor_EmptyId_Throws() =>
        Assert.Throws<ArgumentException>(() => new Tip(Guid.Empty, "Bancos", "texto"));

    [Fact]
    public void Revise_InvalidText_ChangesNothing()
    {
        var tip = new Tip(Guid.NewGuid(), "Bancos", "texto");

        AssertRule(VaultRule.TipTextRequired, () => tip.Revise("Outra", ""));

        Assert.Equal(("Bancos", "texto"), (tip.Description, tip.Text));
    }

    private static void AssertRule(VaultRule expected, Action action) =>
        Assert.Equal(expected, Assert.Throws<VaultRuleException>(action).Rule);
}
