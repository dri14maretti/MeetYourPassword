namespace MeetYourPassword.Application.Dtos;

/// <summary>What can be shown without a key.</summary>
/// <param name="FolderId">Null when the entry is in no folder.</param>
/// <param name="CipherTextPreview">The start of the encrypted data in Base64. Not secret.</param>
public sealed record PasswordEntryDto(
    Guid Id,
    string Description,
    Guid? FolderId,
    string CipherTextPreview,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

// The records below carry secrets, so ToString is overridden: the generated one would print them.

public sealed record CreatePasswordEntryDto(string Description, string Password, string Key, Guid? FolderId = null)
{
    public override string ToString() => nameof(CreatePasswordEntryDto);
}

/// <param name="FolderId">Null takes the entry out of its folder, so it has no default.</param>
/// <param name="CurrentKey">Required only when the password or the key changes.</param>
/// <param name="NewPassword">Null or empty keeps the current password.</param>
/// <param name="NewKey">Null or empty keeps the current key.</param>
public sealed record UpdatePasswordEntryDto(
    Guid Id,
    string Description,
    Guid? FolderId,
    string? CurrentKey = null,
    string? NewPassword = null,
    string? NewKey = null)
{
    public override string ToString() => nameof(UpdatePasswordEntryDto);
}
