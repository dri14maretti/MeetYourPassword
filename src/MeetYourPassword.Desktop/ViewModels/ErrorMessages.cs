using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;

namespace MeetYourPassword.Desktop.ViewModels;

/// <summary>Turns errors from the core into Portuguese text for the user.</summary>
public static class ErrorMessages
{
    public const string KeysDoNotMatch = "As duas chaves não são iguais. Digite a mesma chave nos dois campos.";

    public const string ClipboardBusy = "Outro programa está usando a área de transferência. Tente copiar de novo.";

    /// <returns><c>null</c> for an unexpected error, which must not be hidden.</returns>
    public static string? For(Exception exception) => exception switch
    {
        VaultRuleException { Rule: var rule } => For(rule),
        WrongKeyException => "Esta chave não abre esta senha. Confira maiúsculas, acentos e espaços.",
        EntryNotFoundException => "Esta senha não existe mais no cofre.",
        TipNotFoundException => "Esta dica não existe mais no cofre.",
        FolderNotFoundException => "Esta pasta não existe mais no cofre.",
        VaultStorageException => "Não foi possível acessar o arquivo do cofre. Verifique se ele não está aberto em outro programa.",
        _ => null,
    };

    private static string For(VaultRule rule) => rule switch
    {
        VaultRule.DescriptionRequired => "Escreva uma descrição.",
        VaultRule.DescriptionTooLong => $"A descrição pode ter até {PasswordEntry.DescriptionMaxLength} caracteres.",
        VaultRule.PasswordRequired => "Digite a senha que você quer guardar.",
        VaultRule.PasswordTooLong => $"A senha pode ter até {SecretRules.PasswordMaxLength} caracteres.",
        VaultRule.KeyRequired => "Digite a chave desta senha.",
        VaultRule.KeyTooShort => $"A chave precisa ter pelo menos {SecretRules.KeyMinLength} caracteres.",
        VaultRule.TipTextRequired => "Escreva a dica.",
        VaultRule.TipTextTooLong => $"A dica pode ter até {Tip.TextMaxLength} caracteres.",
        VaultRule.FolderNameRequired => "Escreva o nome da pasta.",
        VaultRule.FolderNameTooLong => $"O nome da pasta pode ter até {Folder.NameMaxLength} caracteres.",
        VaultRule.FolderNameTaken => "Já existe uma pasta com esse nome.",
        _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Rule without a message."),
    };
}
