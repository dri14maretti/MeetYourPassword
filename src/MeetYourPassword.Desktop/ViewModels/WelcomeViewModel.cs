namespace MeetYourPassword.Desktop.ViewModels;

/// <summary>Shown when nothing is selected.</summary>
public sealed class WelcomeViewModel(string title, string message) : PaneViewModel
{
    public string Title { get; } = title;

    public string Message { get; } = message;

    public static WelcomeViewModel ForPasswords(bool isEmpty) => isEmpty
        ? new("Seu cofre está vazio", "Guarde a primeira senha e crie uma chave só para ela. Sem a chave, ninguém consegue ler a senha.")
        : new("Escolha uma senha", "Selecione uma senha na lista e digite a chave dela para ver o conteúdo.");

    public static WelcomeViewModel ForTips(bool isEmpty) => isEmpty
        ? new("Nenhuma dica ainda", "Escreva lembretes que ajudem você a lembrar das suas chaves. Nunca escreva a chave em si: as dicas ficam legíveis no arquivo do cofre.")
        : new("Escolha uma dica", "Selecione uma dica na lista para ler.");

    protected override void ForgetSecrets()
    {
    }
}
