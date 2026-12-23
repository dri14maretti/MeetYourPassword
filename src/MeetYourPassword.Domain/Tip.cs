namespace MeetYourPassword.Domain;

/// <summary>
/// A readable note the user writes to remember a key. It is not linked to any entry, and it must never
/// contain a key. The application cannot check that, because it does not know the keys.
/// </summary>
public sealed class Tip
{
    public const int TextMaxLength = 500;

    public Guid Id { get; }

    public string Description { get; private set; }

    public string Text { get; private set; }

    public Tip(Guid id, string description, string text)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Identifier cannot be empty.", nameof(id));
        }

        Id = id;
        Description = PasswordEntry.NormalizeDescription(description);
        Text = NormalizeText(text);
    }

    public void Revise(string description, string text)
    {
        // Both are validated before either changes.
        var newDescription = PasswordEntry.NormalizeDescription(description);
        var newText = NormalizeText(text);
        Description = newDescription;
        Text = newText;
    }

    private static string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new VaultRuleException(VaultRule.TipTextRequired);
        }

        var trimmed = text.Trim();
        return trimmed.Length <= TextMaxLength
            ? trimmed
            : throw new VaultRuleException(VaultRule.TipTextTooLong);
    }
}
