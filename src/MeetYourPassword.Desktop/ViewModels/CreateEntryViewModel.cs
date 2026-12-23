using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class CreateEntryViewModel(
    IPasswordVaultService vault,
    Func<PasswordEntryDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Key { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string KeyConfirmation { get; set; } = string.Empty;

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (Key != KeyConfirmation)
        {
            ErrorMessage = ErrorMessages.KeysDoNotMatch;
            return;
        }

        var entry = await vault.CreateAsync(new CreatePasswordEntryDto(Description, Password, Key));
        await onSaved(entry);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets() => Password = Key = KeyConfirmation = string.Empty;
}
