using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class EditEntryViewModel(
    PasswordEntryDto entry,
    IReadOnlyList<FolderChoice> folders,
    IPasswordVaultService vault,
    Func<PasswordEntryDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    public Guid EntryId => entry.Id;

    [ObservableProperty]
    public partial string Description { get; set; } = entry.Description;

    /// <summary>"No folder" first, then every folder.</summary>
    public IReadOnlyList<FolderChoice> Folders { get; } = folders;

    public bool HasFolders => Folders.Count > 1;

    [ObservableProperty]
    public partial FolderChoice SelectedFolder { get; set; } = folders.FirstOrDefault(choice => choice.Id == entry.FolderId) ?? folders[0];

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

    /// <summary>Follows a move made in the list, so saving the form does not undo it.</summary>
    public void SelectFolder(Guid? folderId) =>
        SelectedFolder = Folders.FirstOrDefault(choice => choice.Id == folderId) ?? Folders[0];

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (NewKey != NewKeyConfirmation)
        {
            ErrorMessage = ErrorMessages.KeysDoNotMatch;
            return;
        }

        var updated = await vault.UpdateAsync(
            new UpdatePasswordEntryDto(entry.Id, Description, SelectedFolder.Id, CurrentKey, NewPassword, NewKey));
        await onSaved(updated);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets() =>
        NewPassword = NewKey = NewKeyConfirmation = CurrentKey = string.Empty;
}
