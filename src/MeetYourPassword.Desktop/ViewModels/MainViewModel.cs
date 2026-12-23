using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetYourPassword.Application.Dtos;
using MeetYourPassword.Application.Services;
using MeetYourPassword.Desktop.Services;

namespace MeetYourPassword.Desktop.ViewModels;

public sealed partial class MainViewModel(
    IPasswordVaultService vault,
    ISecretClipboard clipboard,
    TimeProvider timeProvider,
    ITheme theme) : ObservableObject
{
    private static readonly CompareInfo Comparer = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;

    private IReadOnlyList<PasswordEntryDto> _allEntries = [];
    private IReadOnlyList<TipDto> _allTips = [];

    public ObservableCollection<PasswordEntryDto> Entries { get; } = [];

    public ObservableCollection<TipDto> Tips { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingPasswords), nameof(NewItemText))]
    public partial bool IsShowingTips { get; set; }

    public bool IsShowingPasswords
    {
        get => !IsShowingTips;
        set => IsShowingTips = !value;
    }

    public string NewItemText => IsShowingTips ? "Nova dica" : "Guardar nova senha";

    public bool IsDark => theme.IsDark;

    /// <summary>Glyph of the icon font: a sun in dark mode, a moon in light mode.</summary>
    public string ThemeIcon => IsDark ? "\uE706" : "\uE708";

    public string ThemeActionText => IsDark ? "Usar modo claro" : "Usar modo escuro";

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PasswordEntryDto? SelectedEntry { get; set; }

    [ObservableProperty]
    public partial TipDto? SelectedTip { get; set; }

    [ObservableProperty]
    public partial PaneViewModel CurrentPane { get; private set; } = WelcomeViewModel.ForPasswords(isEmpty: true);

    /// <summary>Text shown in place of an empty list.</summary>
    [ObservableProperty]
    public partial string? ListMessage { get; private set; }

    public async Task LoadAsync()
    {
        await RefreshAsync(selectedId: null);
        ShowWelcome();
    }

    /// <summary>Hides a revealed password, for when the window is minimized.</summary>
    public void HideSecrets() => (CurrentPane as EntryDetailViewModel)?.Hide();

    [RelayCommand]
    private void NewItem()
    {
        SelectedEntry = null;
        SelectedTip = null;
        CurrentPane = IsShowingTips
            ? new TipFormViewModel(tip: null, vault, OnTipSavedAsync, ShowWelcome)
            : new CreateEntryViewModel(vault, OnSavedAsync, ShowWelcome);
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        theme.SetDark(!theme.IsDark);
        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(ThemeIcon));
        OnPropertyChanged(nameof(ThemeActionText));
    }

    partial void OnIsShowingTipsChanged(bool value)
    {
        SearchText = string.Empty;
        ShowWelcome();
        ApplyFilter(selectedId: null);
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter(CurrentPane switch
    {
        EntryDetailViewModel detail => detail.Entry.Id,
        TipDetailViewModel detail => detail.Tip.Id,
        _ => null,
    });

    partial void OnSelectedEntryChanged(PasswordEntryDto? value)
    {
        // Filtering re-selects the entry that is already open; reopening would lock it again.
        if (value is not null && (CurrentPane as EntryDetailViewModel)?.Entry != value)
        {
            ShowDetail(value);
        }
    }

    partial void OnSelectedTipChanged(TipDto? value)
    {
        if (value is not null && (CurrentPane as TipDetailViewModel)?.Tip != value)
        {
            ShowTip(value);
        }
    }

    partial void OnCurrentPaneChanged(PaneViewModel oldValue, PaneViewModel newValue) => oldValue.Close();

    private void ShowWelcome()
    {
        SelectedEntry = null;
        SelectedTip = null;
        CurrentPane = IsShowingTips
            ? WelcomeViewModel.ForTips(_allTips.Count == 0)
            : WelcomeViewModel.ForPasswords(_allEntries.Count == 0);
    }

    private void ShowDetail(PasswordEntryDto entry) =>
        CurrentPane = new EntryDetailViewModel(entry, vault, clipboard, timeProvider, ShowEdit, OnDeletedAsync);

    private void ShowEdit(PasswordEntryDto entry) =>
        CurrentPane = new EditEntryViewModel(entry, vault, OnSavedAsync, () => ShowDetail(entry));

    private void ShowTip(TipDto tip) => CurrentPane = new TipDetailViewModel(tip, vault, ShowTipForm, OnDeletedAsync);

    private void ShowTipForm(TipDto tip) =>
        CurrentPane = new TipFormViewModel(tip, vault, OnTipSavedAsync, () => ShowTip(tip));

    private async Task OnTipSavedAsync(TipDto tip)
    {
        IsShowingTips = true;
        SearchText = string.Empty;
        ShowTip(tip);
        await RefreshAsync(tip.Id);
    }

    private async Task OnSavedAsync(PasswordEntryDto entry)
    {
        // Encrypting takes a moment, and the user may have opened the tips meanwhile.
        IsShowingTips = false;
        SearchText = string.Empty;
        ShowDetail(entry);
        await RefreshAsync(entry.Id);
    }

    private async Task OnDeletedAsync()
    {
        await RefreshAsync(selectedId: null);
        ShowWelcome();
    }

    private async Task RefreshAsync(Guid? selectedId)
    {
        _allEntries = Sort(await vault.ListAsync(), entry => entry.Description);
        _allTips = Sort(await vault.ListTipsAsync(), tip => tip.Description);
        ApplyFilter(selectedId);
    }

    private void ApplyFilter(Guid? selectedId)
    {
        Fill(Entries, _allEntries.Where(entry => MatchesSearch(entry.Description)));
        Fill(Tips, _allTips.Where(tip => MatchesSearch(tip.Description) || MatchesSearch(tip.Text)));
        SelectedEntry = Entries.FirstOrDefault(entry => entry.Id == selectedId);
        SelectedTip = Tips.FirstOrDefault(tip => tip.Id == selectedId);
        ListMessage = IsShowingTips
            ? GetListMessage(Tips.Count, _allTips.Count, "Nenhuma dica guardada ainda.", "Nenhuma dica com esse texto.")
            : GetListMessage(Entries.Count, _allEntries.Count, "Nenhuma senha guardada ainda.", "Nenhuma senha com essa descrição.");
    }

    private bool MatchesSearch(string text) =>
        Comparer.IndexOf(text, SearchText.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private static IReadOnlyList<T> Sort<T>(IReadOnlyList<T> items, Func<T, string> description) =>
        [.. items.OrderBy(description, Comparer.GetStringComparer(CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace))];

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();

        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    private static string? GetListMessage(int shown, int total, string empty, string noMatch) =>
        shown > 0 ? null : total == 0 ? empty : noMatch;
}
