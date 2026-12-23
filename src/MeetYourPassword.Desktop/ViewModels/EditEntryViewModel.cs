using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class EditEntryViewModel(
    PasswordEntryDto entry,
    IPasswordVaultService vault,
    Func<PasswordEntryDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    [ObservableProperty]
    public partial string Description { get; set; } = entry.Description;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsCurrentKey))]
    public partial string NewPassword { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsCurrentKey))]
    public partial string NewKey { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewKeyConfirmation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentKey { get; set; } = string.Empty;

    public bool NeedsCurrentKey => NewPassword.Length > 0 || NewKey.Length > 0;

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (NewKey != NewKeyConfirmation)
        {
            ErrorMessage = ErrorMessages.KeysDoNotMatch;
            return;
        }

        var updated = await vault.UpdateAsync(
            new UpdatePasswordEntryDto(entry.Id, Description, CurrentKey, NewPassword, NewKey));
        await onSaved(updated);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets() =>
        NewPassword = NewKey = NewKeyConfirmation = CurrentKey = string.Empty;
}
