using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class FolderDetailViewModel(
    FolderDto folder,
    int entryCount,
    IPasswordVaultService vault,
    Action<FolderDto> onEdit,
    Func<Task> onDeleted) : PaneViewModel
{
    public FolderDto Folder { get; } = folder;

    public string CountText { get; } = $"Pasta com {FolderRow.CountText(entryCount)}";

    [ObservableProperty]
    public partial bool IsConfirmingDelete { get; private set; }

    [RelayCommand]
    private void Edit() => onEdit(Folder);

    [RelayCommand]
    private void AskDelete() => IsConfirmingDelete = true;

    [RelayCommand]
    private void KeepFolder() => IsConfirmingDelete = false;

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async () =>
    {
        await vault.DeleteFolderAsync(Folder.Id);
        await onDeleted();
    });

    protected override void ForgetSecrets()
    {
    }
}
