namespace MeetYourPassword.Domain;

/// <summary>A saved password: a readable description and an encrypted secret.</summary>
public sealed class PasswordEntry
{
    public const int DescriptionMaxLength = 120;

    public Guid Id { get; }

    public string Description { get; private set; }

    public EncryptedSecret Secret { get; private set; }

    /// <summary>The folder the entry is in, or <c>null</c> when it is in none.</summary>
    public Guid? FolderId { get; private set; }

    public DateTime CreatedAtUtc { get; }

    public DateTime UpdatedAtUtc { get; private set; }

    public PasswordEntry(Guid id, string description, EncryptedSecret secret, Guid? folderId, DateTime createdAtUtc)
        : this(id, description, secret, folderId, createdAtUtc, createdAtUtc)
    {
    }

    /// <summary>Rebuilds an entry read from storage.</summary>
    public PasswordEntry(
        Guid id,
        string description,
        EncryptedSecret secret,
        Guid? folderId,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Identifier cannot be empty.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(secret);
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));

        Id = id;
        Description = NormalizeDescription(description);
        Secret = secret;
        FolderId = folderId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Rename(string description, DateTime updatedAtUtc)
    {
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));
        Description = NormalizeDescription(description);
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <param name="folderId">The new folder, or <c>null</c> to take the entry out of its folder.</param>
    public void MoveTo(Guid? folderId, DateTime updatedAtUtc)
    {
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));
        FolderId = folderId;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void ReplaceSecret(EncryptedSecret secret, DateTime updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(secret);
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));
        Secret = secret;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Trims and validates a description. Public so callers can fail before the slow encryption.</summary>
    public static string NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new VaultRuleException(VaultRule.DescriptionRequired);
        }

        var trimmed = description.Trim();
        return trimmed.Length <= DescriptionMaxLength
            ? trimmed
            : throw new VaultRuleException(VaultRule.DescriptionTooLong);
    }

    private static void EnsureUtc(DateTime value, string paramName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", paramName);
        }
    }
}
