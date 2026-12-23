namespace MeetYourPassword.Domain;

/// <summary>Thrown when user input breaks a <see cref="VaultRule"/>. It never carries the rejected value.</summary>
public sealed class VaultRuleException(VaultRule rule) : Exception($"Vault rule broken: {rule}.")
{
    public VaultRule Rule { get; } = rule;
}
