namespace MeetYourPassword.Domain;

/// <summary>A business rule a user can break. Each front end translates these into its own language.</summary>
public enum VaultRule
{
    DescriptionRequired,
    DescriptionTooLong,
    PasswordRequired,
    PasswordTooLong,
    KeyRequired,
    KeyTooShort,
    TipTextRequired,
    TipTextTooLong,
    FolderNameRequired,
    FolderNameTooLong,
    FolderNameTaken,
}
