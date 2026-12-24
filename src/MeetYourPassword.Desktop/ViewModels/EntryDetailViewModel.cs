using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;
using MeetYourPassword.Desktop.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class EntryDetailViewModel(
    PasswordEntryDto entry,
    IPasswordVaultService vault,
    ISecretClipboard clipboard,
    TimeProvider timeProvider,
    Action<PasswordEntryDto> onEdit,
    Func<Task> onDeleted) : PaneViewModel
{
    public const int VisibleSeconds = 30;

    private CancellationTokenSource? _countdown;

    /// <summary>Set again when the entry changes folder, which keeps an open password open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdatedText))]
    public partial PasswordEntryDto Entry { get; set; } = entry;

    public string UpdatedText => $"Atualizada em {Entry.UpdatedAtUtc.ToLocalTime():dd/MM/yyyy 'às' HH:mm}";

    [ObservableProperty]
    public partial string Key { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRevealed))]
    public partial string? RevealedPassword { get; private set; }

    [ObservableProperty]
    public partial int SecondsLeft { get; private set; }

    [ObservableProperty]
    public partial string? Notice { get; private set; }

    [ObservableProperty]
    public partial bool IsConfirmingDelete { get; private set; }

    public bool IsRevealed => RevealedPassword is not null;

    [RelayCommand]
    private Task RevealAsync() => RunAsync(async () =>
    {
        var password = await vault.RevealAsync(Entry.Id, Key);

        // The user may have moved to another entry while the key was being checked.
        if (IsClosed)
        {
            return;
        }

        Key = string.Empty;
        RevealedPassword = password;
        StartCountdown();
    });

    [RelayCommand]
    public void Hide() => ForgetSecrets();

    [RelayCommand]
    private void Copy()
    {
        if (RevealedPassword is null)
        {
            return;
        }

        var copied = clipboard.TryCopy(RevealedPassword, TimeSpan.FromSeconds(VisibleSeconds));
        ErrorMessage = copied ? null : ErrorMessages.ClipboardBusy;
        Notice = copied ? $"Senha copiada. Ela sai da área de transferência em {VisibleSeconds} segundos." : null;
    }

    [RelayCommand]
    private void Edit() => onEdit(Entry);

    [RelayCommand]
    private void AskDelete() => IsConfirmingDelete = true;

    [RelayCommand]
    private void KeepEntry() => IsConfirmingDelete = false;

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async () =>
    {
        await vault.DeleteAsync(Entry.Id);
        await onDeleted();
    });

    protected override void ForgetSecrets()
    {
        _countdown?.Cancel();
        _countdown = null;
        Key = string.Empty;
        RevealedPassword = null;
        Notice = null;
    }

    private async void StartCountdown()
    {
        _countdown?.Cancel();
        var countdown = _countdown = new CancellationTokenSource();

        try
        {
            for (SecondsLeft = VisibleSeconds; SecondsLeft > 0; SecondsLeft--)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), timeProvider, countdown.Token);
            }

            ForgetSecrets();
        }
        catch (OperationCanceledException)
        {
            // Hidden before the time ran out.
        }
    }
}
