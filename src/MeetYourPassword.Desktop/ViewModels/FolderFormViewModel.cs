using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

/// <param name="folder">The folder to rename, or <c>null</c> to create one.</param>
public sealed partial class FolderFormViewModel(
    FolderDto? folder,
    IPasswordVaultService vault,
    Func<FolderDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    public string Title { get; } = folder is null ? "Nova pasta" : "Renomear pasta";

    [ObservableProperty]
    public partial string Name { get; set; } = folder?.Name ?? string.Empty;

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var saved = folder is null
            ? await vault.CreateFolderAsync(Name)
            : await vault.RenameFolderAsync(folder with { Name = Name });
        await onSaved(saved);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets()
    {
    }
}
