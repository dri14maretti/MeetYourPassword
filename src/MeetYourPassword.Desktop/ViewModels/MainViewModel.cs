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

    // A search opens every folder it finds, except the ones the user closes during it.
    private readonly HashSet<Guid> _openFolders = [];
    private readonly HashSet<Guid> _foldersClosedInSearch = [];

    private IReadOnlyList<PasswordEntryDto> _allEntries = [];
    private IReadOnlyList<FolderDto> _allFolders = [];
    private IReadOnlyList<TipDto> _allTips = [];

    /// <summary>Folders, with their passwords below them when open, then the passwords in no folder.</summary>
    public ObservableCollection<VaultRow> Rows { get; } = [];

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
    public partial VaultRow? SelectedRow { get; set; }

    [ObservableProperty]
    public partial TipDto? SelectedTip { get; set; }

    [ObservableProperty]
    public partial PaneViewModel CurrentPane { get; private set; } = WelcomeViewModel.ForPasswords(isEmpty: true);

    /// <summary>Text shown in place of an empty list.</summary>
    [ObservableProperty]
    public partial string? ListMessage { get; private set; }

    /// <summary>Why the last dragged password did not move.</summary>
    [ObservableProperty]
    public partial string? MoveError { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLeaveFolder))]
    public partial EntryRow? DraggedRow { get; private set; }

    /// <summary>Whether to show the place that takes a password out of its folder.</summary>
    public bool CanLeaveFolder => DraggedRow is { IsInFolder: true };

    /// <summary>Whether dropping the dragged password now would take it out of its folder.</summary>
    [ObservableProperty]
    public partial bool IsLeavingFolder { get; private set; }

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
        // With a folder open on the right, the new password starts in it.
        var folderId = (CurrentPane as FolderDetailViewModel)?.Folder.Id;
        SelectedRow = null;
        SelectedTip = null;
        CurrentPane = IsShowingTips
            ? new TipFormViewModel(tip: null, vault, OnTipSavedAsync, ShowWelcome)
            : new CreateEntryViewModel(FolderChoice.ListFor(_allFolders), folderId, vault, OnSavedAsync, ShowWelcome);
    }

    [RelayCommand]
    private void NewFolder()
    {
        IsShowingPasswords = true;
        SelectedRow = null;
        CurrentPane = new FolderFormViewModel(folder: null, vault, OnFolderSavedAsync, ShowWelcome);
    }

    /// <summary>Opens or closes a folder in the list. The right side of the window does not change.</summary>
    [RelayCommand]
    private void ToggleFolder(FolderRow row)
    {
        var index = Rows.IndexOf(row);

        if (index < 0)
        {
            return;
        }

        // Only the rows of this folder change, so the keyboard focus stays on it.
        row.IsExpanded = !row.IsExpanded;
        Remember(row);

        if (row.IsExpanded)
        {
            foreach (var entry in row.Entries)
            {
                Rows.Insert(++index, new EntryRow(entry));
            }

            SelectedRow ??= Rows.FirstOrDefault(candidate => candidate.Id == OpenItemId);
            return;
        }

        if (SelectedRow is EntryRow selected && selected.Entry.FolderId == row.Id)
        {
            SelectedRow = null;
        }

        for (var remaining = row.Entries.Count; remaining > 0; remaining--)
        {
            Rows.RemoveAt(index + 1);
        }
    }

    public void StartDrag(EntryRow row)
    {
        row.IsDragged = true;
        DraggedRow = row;
    }

    /// <summary>Marks where the dragged password would go.</summary>
    /// <param name="over">The row under the pointer, or null outside every folder.</param>
    /// <returns>Whether dropping it there changes anything.</returns>
    public bool DragOver(VaultRow? over)
    {
        var target = FolderIdOf(over);
        var moves = DraggedRow is { } dragged && dragged.Entry.FolderId != target;
        MarkDropTarget(moves ? target : null);
        IsLeavingFolder = moves && target is null;
        return moves;
    }

    public void LeaveDropTarget()
    {
        MarkDropTarget(folderId: null);
        IsLeavingFolder = false;
    }

    public void EndDrag()
    {
        LeaveDropTarget();
        DraggedRow?.IsDragged = false;
        DraggedRow = null;
    }

    /// <summary>Moves the dragged password. What is open on the right stays open.</summary>
    public async Task DropAsync(VaultRow? over)
    {
        var entryId = DraggedRow?.Id;
        var moves = DragOver(over);
        EndDrag();
        MoveError = null;

        // Read again by id, because the row may be older than the last change to the password.
        if (!moves || _allEntries.FirstOrDefault(entry => entry.Id == entryId) is not { } current)
        {
            return;
        }

        try
        {
            await MoveAsync(current, FolderIdOf(over));
        }
        catch (Exception exception) when (ErrorMessages.For(exception) is not null)
        {
            MoveError = ErrorMessages.For(exception);
        }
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

    private Guid? OpenItemId => CurrentPane switch
    {
        EntryDetailViewModel detail => detail.Entry.Id,
        FolderDetailViewModel detail => detail.Folder.Id,
        TipDetailViewModel detail => detail.Tip.Id,
        _ => null,
    };

    partial void OnSearchTextChanged(string value)
    {
        _foldersClosedInSearch.Clear();
        ApplyFilter(OpenItemId);
    }

    partial void OnSelectedRowChanged(VaultRow? value)
    {
        // Filtering re-selects the item that is already open; reopening a password would lock it again.
        switch (value)
        {
            case EntryRow row when (CurrentPane as EntryDetailViewModel)?.Entry != row.Entry:
                ShowDetail(row.Entry);
                break;
            case FolderRow row when (CurrentPane as FolderDetailViewModel)?.Folder != row.Folder:
                ShowFolder(row.Folder);
                break;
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
        SelectedRow = null;
        SelectedTip = null;
        CurrentPane = IsShowingTips
            ? WelcomeViewModel.ForTips(_allTips.Count == 0)
            : WelcomeViewModel.ForPasswords(_allEntries.Count == 0);
    }

    private void ShowDetail(PasswordEntryDto entry) =>
        CurrentPane = new EntryDetailViewModel(entry, vault, clipboard, timeProvider, ShowEdit, OnDeletedAsync);

    // The password can change folder while the form is open, so cancelling looks for its current state.
    private void ShowEdit(PasswordEntryDto entry) =>
        CurrentPane = new EditEntryViewModel(
            entry,
            FolderChoice.ListFor(_allFolders),
            vault,
            OnSavedAsync,
            () => ShowDetail(_allEntries.FirstOrDefault(current => current.Id == entry.Id) ?? entry));

    private void ShowFolder(FolderDto folder) =>
        CurrentPane = new FolderDetailViewModel(
            folder, _allEntries.Count(entry => entry.FolderId == folder.Id), vault, ShowFolderForm, OnDeletedAsync);

    private void ShowFolderForm(FolderDto folder) =>
        CurrentPane = new FolderFormViewModel(folder, vault, OnFolderSavedAsync, () => ShowFolder(folder));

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

    private async Task OnFolderSavedAsync(FolderDto folder)
    {
        IsShowingTips = false;
        SearchText = string.Empty;
        ShowFolder(folder);
        await RefreshAsync(folder.Id);
    }

    private async Task OnSavedAsync(PasswordEntryDto entry)
    {
        // Encrypting takes a moment, and the user may have opened the tips meanwhile.
        IsShowingTips = false;
        SearchText = string.Empty;

        if (entry.FolderId is { } folderId)
        {
            _openFolders.Add(folderId);
        }

        ShowDetail(entry);
        await RefreshAsync(entry.Id);
    }

    private async Task MoveAsync(PasswordEntryDto entry, Guid? folderId)
    {
        var moved = await vault.UpdateAsync(new UpdatePasswordEntryDto(entry.Id, entry.Description, folderId));

        switch (CurrentPane)
        {
            case EntryDetailViewModel detail when detail.Entry.Id == moved.Id:
                detail.Entry = moved;
                break;
            case EditEntryViewModel form when form.EntryId == moved.Id:
                form.SelectFolder(moved.FolderId);
                break;
        }

        await RefreshAsync(OpenItemId);

        // Counts its passwords again.
        if (CurrentPane is FolderDetailViewModel folder)
        {
            ShowFolder(folder.Folder);
        }
    }

    private async Task OnDeletedAsync()
    {
        await RefreshAsync(selectedId: null);
        ShowWelcome();
    }

    private async Task RefreshAsync(Guid? selectedId)
    {
        _allEntries = Sort(await vault.ListAsync(), entry => entry.Description);
        _allFolders = Sort(await vault.ListFoldersAsync(), folder => folder.Name);
        _allTips = Sort(await vault.ListTipsAsync(), tip => tip.Description);
        ApplyFilter(selectedId);
    }

    private void ApplyFilter(Guid? selectedId)
    {
        MoveError = null;
        Fill(Rows, BuildRows());
        Fill(Tips, _allTips.Where(tip => MatchesSearch(tip.Description) || MatchesSearch(tip.Text)));
        SelectedRow = Rows.FirstOrDefault(row => row.Id == selectedId);
        SelectedTip = Tips.FirstOrDefault(tip => tip.Id == selectedId);
        ListMessage = IsShowingTips
            ? GetListMessage(Tips.Count, _allTips.Count, "Nenhuma dica guardada ainda.", "Nenhuma dica com esse texto.")
            : GetListMessage(Rows.Count, _allEntries.Count, "Nenhuma senha guardada ainda.", "Nenhuma senha ou pasta com esse texto.");
    }

    private IEnumerable<VaultRow> BuildRows()
    {
        foreach (var folder in _allFolders)
        {
            // Finding a folder by its name shows everything in it.
            var isFound = MatchesSearch(folder.Name);
            var row = new FolderRow(
                folder,
                [.. _allEntries.Where(entry => entry.FolderId == folder.Id && (isFound || MatchesSearch(entry.Description)))],
                IsSearching ? !_foldersClosedInSearch.Contains(folder.Id) : _openFolders.Contains(folder.Id));

            if (!isFound && row.Entries.Count == 0)
            {
                continue;
            }

            yield return row;

            if (row.IsExpanded)
            {
                foreach (var entry in row.Entries)
                {
                    yield return new EntryRow(entry);
                }
            }
        }

        foreach (var entry in _allEntries.Where(entry => entry.FolderId is null && MatchesSearch(entry.Description)))
        {
            yield return new EntryRow(entry);
        }
    }

    private static Guid? FolderIdOf(VaultRow? row) => row switch
    {
        FolderRow folder => folder.Id,
        EntryRow entry => entry.Entry.FolderId,
        _ => null,
    };

    private void MarkDropTarget(Guid? folderId)
    {
        foreach (var row in Rows)
        {
            row.IsDropTarget = row.Id == folderId;
        }
    }

    private bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    private void Remember(FolderRow row)
    {
        var folders = IsSearching ? _foldersClosedInSearch : _openFolders;
        _ = row.IsExpanded != IsSearching ? folders.Add(row.Id) : folders.Remove(row.Id);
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
