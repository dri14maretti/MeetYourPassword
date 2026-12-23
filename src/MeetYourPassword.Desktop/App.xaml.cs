using System.IO;
using System.Windows;
using System.Windows.Threading;
using MeetYourPassword.Application;
using MeetYourPassword.Desktop.Services;
using MeetYourPassword.Desktop.ViewModels;
using MeetYourPassword.Desktop.Views;
using MeetYourPassword.Infrastructure;
using MeetYourPassword.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace MeetYourPassword.Desktop;

/// <summary>Composition root. The only place where the desktop application knows the infrastructure.</summary>
public partial class App : System.Windows.Application
{
    private const string AppTitle = "Meet Your Password";

    /// <summary>Points the application at another vault file, for manual testing.</summary>
    private const string VaultArgument = "--vault=";

    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        var vaultPath = GetVaultPath(e.Args);
        var theme = new WindowsTheme(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(vaultPath))!, "theme.txt"));
        theme.Load();

        _services = new ServiceCollection()
            .AddVaultApplication()
            .AddVaultInfrastructure(vaultPath)
            .AddSingleton<ITheme>(theme)
            .AddSingleton<ISecretClipboard, WindowsSecretClipboard>()
            .AddSingleton<MainViewModel>()
            .AddSingleton<MainWindow>()
            .BuildServiceProvider();

        try
        {
            await _services.GetRequiredService<VaultDatabase>().InitializeAsync();
            await _services.GetRequiredService<MainViewModel>().LoadAsync();
        }
        catch (Exception exception) when (ErrorMessages.For(exception) is not null)
        {
            ShowError(ErrorMessages.For(exception)!);
            Shutdown(1);
            return;
        }

        _services.GetRequiredService<MainWindow>().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.GetRequiredService<ISecretClipboard>().Clear();
        _services?.Dispose();
        base.OnExit(e);
    }

    private static string GetVaultPath(string[] args)
    {
        var custom = args.FirstOrDefault(arg => arg.StartsWith(VaultArgument, StringComparison.Ordinal));
        return custom is not null
            ? custom[VaultArgument.Length..]
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeetYourPassword", "vault.db");
    }

    private static void ShowError(string message) =>
        MessageBox.Show(message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);

    // Only the error type is shown: an exception message could contain something the user typed.
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowError($"O programa encontrou um erro inesperado e precisa fechar. Suas senhas salvas não foram alteradas.\n\n{e.Exception.GetType().Name}");
        e.Handled = true;
        Shutdown(1);
    }
}
