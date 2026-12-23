using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class TipDetailViewModel(
    TipDto tip,
    IPasswordVaultService vault,
    Action<TipDto> onEdit,
    Func<Task> onDeleted) : PaneViewModel
{
    public TipDto Tip { get; } = tip;

    [ObservableProperty]
    public partial bool IsConfirmingDelete { get; private set; }

    [RelayCommand]
    private void Edit() => onEdit(Tip);

    [RelayCommand]
    private void AskDelete() => IsConfirmingDelete = true;

    [RelayCommand]
    private void KeepTip() => IsConfirmingDelete = false;

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async () =>
    {
        await vault.DeleteTipAsync(Tip.Id);
        await onDeleted();
    });

    protected override void ForgetSecrets()
    {
    }
}
