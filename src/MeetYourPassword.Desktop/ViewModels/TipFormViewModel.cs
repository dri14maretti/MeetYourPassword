using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;

namespace MeetYourPassword.Desktop.ViewModels;

/// <param name="tip">The tip to edit, or <c>null</c> to create one.</param>
public sealed partial class TipFormViewModel(
    TipDto? tip,
    IPasswordVaultService vault,
    Func<TipDto, Task> onSaved,
    Action onCancelled) : PaneViewModel
{
    public string Title { get; } = tip is null ? "Nova dica" : "Editar dica";

    [ObservableProperty]
    public partial string Description { get; set; } = tip?.Description ?? string.Empty;

    [ObservableProperty]
    public partial string Text { get; set; } = tip?.Text ?? string.Empty;

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var saved = tip is null
            ? await vault.CreateTipAsync(Description, Text)
            : await vault.UpdateTipAsync(tip with { Description = Description, Text = Text });
        await onSaved(saved);
    });

    [RelayCommand]
    private void Cancel() => onCancelled();

    protected override void ForgetSecrets()
    {
    }
}
