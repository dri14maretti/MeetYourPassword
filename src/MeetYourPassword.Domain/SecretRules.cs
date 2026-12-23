namespace MeetYourPassword.Domain;

/// <summary>Rules for the two values that are never stored readable: the password and its key.</summary>
public static class SecretRules
{
    public const int PasswordMaxLength = 1024;
    public const int KeyMinLength = 8;

    public static void EnsureValidPassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new VaultRuleException(VaultRule.PasswordRequired);
        }

        if (password.Length > PasswordMaxLength)
        {
            throw new VaultRuleException(VaultRule.PasswordTooLong);
        }
    }

    /// <summary>Applies when a key is chosen.</summary>
    public static void EnsureValidNewKey(string? key)
    {
        EnsureKeyProvided(key);

        if (key!.Length < KeyMinLength)
        {
            throw new VaultRuleException(VaultRule.KeyTooShort);
        }
    }

    /// <summary>
    /// Applies when unlocking. Length is not checked, so raising <see cref="KeyMinLength"/> later
    /// can never lock the user out of an older entry.
    /// </summary>
    public static void EnsureKeyProvided(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new VaultRuleException(VaultRule.KeyRequired);
        }
    }
}
