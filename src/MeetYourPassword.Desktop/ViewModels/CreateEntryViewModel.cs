using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

/// <param name="folderId">The folder selected at first.</param>
public sealed partial class CreateEntryViewModel(
    IReadOnlyList<FolderChoice> folders,
    Guid? folderId,
    IPasswordVaultService vault,
    Func<PasswordEntryDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    /// <summary>"No folder" first, then every folder.</summary>
    public IReadOnlyList<FolderChoice> Folders { get; } = folders;

    public bool HasFolders => Folders.Count > 1;

    [ObservableProperty]
    public partial FolderChoice SelectedFolder { get; set; } = folders.FirstOrDefault(choice => choice.Id == folderId) ?? folders[0];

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

        var entry = await vault.CreateAsync(new CreatePasswordEntryDto(Description, Password, Key, SelectedFolder.Id));
        await onSaved(entry);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets() => Password = Key = KeyConfirmation = string.Empty;
}
