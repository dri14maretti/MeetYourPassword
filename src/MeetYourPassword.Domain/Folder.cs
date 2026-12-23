namespace MeetYourPassword.Domain;

/// <summary>A readable name that groups entries. It has no key and cannot contain other folders.</summary>
public sealed class Folder
{
    public const int NameMaxLength = 60;

    public Guid Id { get; }

    public string Name { get; private set; }

    public Folder(Guid id, string name)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Identifier cannot be empty.", nameof(id));
        }

        Id = id;
        Name = NormalizeName(name);
    }

    public void Rename(string name) => Name = NormalizeName(name);

    /// <summary>Two folders with the same name could not be told apart in a list.</summary>
    public bool ConflictsWith(Folder other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id != other.Id && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new VaultRuleException(VaultRule.FolderNameRequired);
        }

        var trimmed = name.Trim();
        return trimmed.Length <= NameMaxLength
            ? trimmed
            : throw new VaultRuleException(VaultRule.FolderNameTooLong);
    }
}
