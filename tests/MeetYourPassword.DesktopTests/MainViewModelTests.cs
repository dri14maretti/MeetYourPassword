using MeetYourPassword.Desktop.ViewModels;
using Microsoft.Extensions.Time.Testing;

namespace MeetYourPassword.DesktopTests;

public sealed class MainViewModelTests
{
    private const string Key = "chave-secreta";

    private readonly FakeVault _vault = new();
    private readonly FakeClipboard _clipboard = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeTheme _theme = new();
    private readonly MainViewModel _main;

    public MainViewModelTests() => _main = new MainViewModel(_vault, _clipboard, _time, _theme);

    [Fact]
    public async Task Reveal_RightKey_ShowsPasswordAndForgetsKey()
    {
        var detail = await OpenDetailAsync();

        await RevealAsync(detail);

        Assert.Equal("S3nha!", detail.RevealedPassword);
        Assert.Empty(detail.Key);
    }

    [Fact]
    public async Task Reveal_WrongKey_ShowsErrorAndStaysLocked()
    {
        var detail = await OpenDetailAsync();
        detail.Key = "errada";

        await detail.RevealCommand.ExecuteAsync(null);

        Assert.False(detail.IsRevealed);
        Assert.StartsWith("Esta chave não abre esta senha", detail.ErrorMessage);
    }

    [Fact]
    public async Task Reveal_AfterThirtySeconds_HidesPassword()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        for (var second = EntryDetailViewModel.VisibleSeconds; second > 0; second--)
        {
            Assert.True(detail.IsRevealed);
            _time.Advance(TimeSpan.FromSeconds(1));
            await WaitUntilAsync(() => detail.SecondsLeft == second - 1);
        }

        await WaitUntilAsync(() => !detail.IsRevealed);
    }

    [Fact]
    public async Task SelectingAnotherEntry_ForgetsRevealedPassword()
    {
        var other = _vault.Add("Banco", "1234", "outra-chave");
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        Select(other.Id);

        Assert.False(detail.IsRevealed);
        Assert.Equal(other, Assert.IsType<EntryDetailViewModel>(_main.CurrentPane).Entry);
    }

    [Fact]
    public async Task SelectingAnotherEntry_WhileKeyIsBeingChecked_NeverShowsPassword()
    {
        var other = _vault.Add("Banco", "1234", "outra-chave");
        var detail = await OpenDetailAsync();
        _vault.RevealGate = new TaskCompletionSource();
        detail.Key = Key;
        var reveal = detail.RevealCommand.ExecuteAsync(null);

        Select(other.Id);
        _vault.RevealGate.SetResult();
        await reveal;

        Assert.False(detail.IsRevealed);
    }

    [Fact]
    public async Task HideSecrets_WhenMinimized_HidesPassword()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        _main.HideSecrets();

        Assert.False(detail.IsRevealed);
    }

    [Fact]
    public async Task Copy_Revealed_UsesLimitedLifetime()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        detail.CopyCommand.Execute(null);

        Assert.Equal("S3nha!", _clipboard.Content);
        Assert.Equal(TimeSpan.FromSeconds(30), _clipboard.Lifetime);
    }

    [Fact]
    public async Task Save_KeysDiffer_StoresNothingAndKeepsForm()
    {
        await _main.LoadAsync();
        _main.NewItemCommand.Execute(null);
        var form = Assert.IsType<CreateEntryViewModel>(_main.CurrentPane);
        (form.Description, form.Password, form.Key, form.KeyConfirmation) = ("Gmail", "S3nha!", Key, "chave-secretA");

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal(ErrorMessages.KeysDoNotMatch, form.ErrorMessage);
        Assert.Empty(await _vault.ListAsync());
        Assert.Equal("S3nha!", form.Password);
    }

    [Fact]
    public async Task Save_ValidForm_SelectsNewEntryAndForgetsSecrets()
    {
        await _main.LoadAsync();
        _main.NewItemCommand.Execute(null);
        var form = Assert.IsType<CreateEntryViewModel>(_main.CurrentPane);
        (form.Description, form.Password, form.Key, form.KeyConfirmation) = ("Gmail", "S3nha!", Key, Key);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Gmail", _main.SelectedRow?.Name);
        Assert.False(Assert.IsType<EntryDetailViewModel>(_main.CurrentPane).IsRevealed);
        Assert.Equal(("", "", ""), (form.Password, form.Key, form.KeyConfirmation));
    }

    [Fact]
    public async Task Search_IgnoresCaseAndAccents_AndKeepsOpenEntryRevealed()
    {
        _vault.Add("Cartão São João", "1", Key);
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        _main.SearchText = "SAO joao";
        Assert.Equal("Cartão São João", Assert.Single(_main.Rows).Name);

        _main.SearchText = string.Empty;
        Assert.Same(detail, _main.CurrentPane);
        Assert.Equal(detail.Entry.Id, _main.SelectedRow?.Id);
        Assert.True(detail.IsRevealed);
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesEntryAndShowsWelcome()
    {
        var detail = await OpenDetailAsync();
        detail.AskDeleteCommand.Execute(null);
        Assert.True(detail.IsConfirmingDelete);
        Assert.Single(await _vault.ListAsync());

        await detail.DeleteCommand.ExecuteAsync(null);

        Assert.Empty(_main.Rows);
        Assert.IsType<WelcomeViewModel>(_main.CurrentPane);
    }

    [Fact]
    public async Task ShowingTips_WhilePasswordIsRevealed_HidesPassword()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        _main.IsShowingTips = true;

        Assert.False(detail.IsRevealed);
        Assert.IsType<WelcomeViewModel>(_main.CurrentPane);
    }

    [Fact]
    public async Task Tip_CreateEditDelete_KeepsListAndPaneInStep()
    {
        await _main.LoadAsync();
        _main.IsShowingTips = true;
        Assert.Equal("Nenhuma dica guardada ainda.", _main.ListMessage);

        _main.NewItemCommand.Execute(null);
        await SaveTipAsync("Bancos", "O nome do cachorro");
        Assert.Equal("Bancos", _main.SelectedTip?.Description);

        Assert.IsType<TipDetailViewModel>(_main.CurrentPane).EditCommand.Execute(null);
        await SaveTipAsync("Bancos", "O nome da gata");
        var detail = Assert.IsType<TipDetailViewModel>(_main.CurrentPane);
        Assert.Equal("O nome da gata", detail.Tip.Text);

        detail.AskDeleteCommand.Execute(null);
        Assert.Single(_main.Tips);
        await detail.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(_main.Tips);
        Assert.IsType<WelcomeViewModel>(_main.CurrentPane);
    }

    [Fact]
    public async Task Search_InTips_LooksAtDescriptionAndText_AndClearsOnSectionChange()
    {
        await _vault.CreateTipAsync("Bancos", "a música do João");
        await _vault.CreateTipAsync("E-mails", "o apelido da escola");
        await _main.LoadAsync();
        _main.IsShowingTips = true;

        _main.SearchText = "joao";
        Assert.Equal("Bancos", Assert.Single(_main.Tips).Description);

        _main.IsShowingPasswords = true;
        Assert.Empty(_main.SearchText);
        Assert.Equal(2, _main.Tips.Count);
    }

    [Fact]
    public async Task Save_TipsOpenedMeanwhile_ReturnsToPasswords()
    {
        await _main.LoadAsync();
        _main.NewItemCommand.Execute(null);
        var form = Assert.IsType<CreateEntryViewModel>(_main.CurrentPane);
        (form.Description, form.Password, form.Key, form.KeyConfirmation) = ("Gmail", "S3nha!", Key, Key);
        var gate = _vault.CreateGate = new TaskCompletionSource();
        var save = form.SaveCommand.ExecuteAsync(null);

        _main.IsShowingTips = true;
        gate.SetResult();
        await save;

        Assert.True(_main.IsShowingPasswords);
        Assert.Equal("Gmail", _main.SelectedRow?.Name);
        Assert.IsType<EntryDetailViewModel>(_main.CurrentPane);
    }

    [Fact]
    public async Task Folders_OpenAndClose_ShowTheirPasswordsAboveTheOthers()
    {
        var folder = await AddFolderAsync("Bancos", "Nubank", "Itaú");
        _vault.Add("Academia", "1", Key);
        await _main.LoadAsync();
        AssertRows("Bancos", "Academia");

        Toggle(folder.Id);
        AssertRows("Bancos", "Itaú", "Nubank", "Academia");
        Assert.Equal("Pasta Bancos, 2 senhas, aberta", _main.Rows[0].AccessibleName);

        Toggle(folder.Id);
        AssertRows("Bancos", "Academia");
    }

    [Fact]
    public async Task Folders_ClosedAndOpenedAroundARevealedPassword_KeepItOpen()
    {
        var folder = await AddFolderAsync("Bancos", "Itaú");
        await _main.LoadAsync();
        Toggle(folder.Id);
        Select(_main.Rows[1].Id);
        var detail = Assert.IsType<EntryDetailViewModel>(_main.CurrentPane);
        await RevealAsync(detail);

        Toggle(folder.Id);
        Assert.Null(_main.SelectedRow);
        Assert.True(detail.IsRevealed);

        Toggle(folder.Id);
        Assert.Equal(detail.Entry.Id, _main.SelectedRow?.Id);
        Assert.Same(detail, _main.CurrentPane);
        Assert.True(detail.IsRevealed);
    }

    [Fact]
    public async Task SelectingAFolder_ForgetsRevealedPassword()
    {
        var folder = await AddFolderAsync("Bancos", "Itaú");
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        Select(folder.Id);

        Assert.False(detail.IsRevealed);
        Assert.Equal("Pasta com 1 senha", Assert.IsType<FolderDetailViewModel>(_main.CurrentPane).CountText);
    }

    [Fact]
    public async Task NewFolder_WhilePasswordIsRevealed_HidesPassword()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        _main.NewFolderCommand.Execute(null);

        Assert.False(detail.IsRevealed);
    }

    [Fact]
    public async Task Search_LooksInClosedFolders_AndThenClosesThemAgain()
    {
        await AddFolderAsync("Bancos", "Itaú", "Nubank");
        await AddFolderAsync("Viagem", "Hotel");
        _vault.Add("Gmail", "1", Key);
        await _main.LoadAsync();

        _main.SearchText = "itau";
        AssertRows("Bancos", "Itaú");

        // The name of a folder finds everything in it.
        _main.SearchText = "banco";
        AssertRows("Bancos", "Itaú", "Nubank");

        Toggle(_main.Rows[0].Id);
        AssertRows("Bancos");

        _main.SearchText = string.Empty;
        AssertRows("Bancos", "Viagem", "Gmail");
    }

    [Fact]
    public async Task Folder_CreateRenameDelete_KeepsItsPasswords()
    {
        await _main.LoadAsync();
        _main.IsShowingTips = true;
        _main.NewFolderCommand.Execute(null);
        Assert.True(_main.IsShowingPasswords);
        await SaveFolderAsync("Banco");
        Assert.Equal("Banco", _main.SelectedRow?.Name);

        // A password created with the folder open starts in it.
        _main.NewItemCommand.Execute(null);
        var form = Assert.IsType<CreateEntryViewModel>(_main.CurrentPane);
        Assert.Equal("Banco", form.SelectedFolder.Name);
        (form.Description, form.Password, form.Key, form.KeyConfirmation) = ("Itaú", "S3nha!", Key, Key);
        await form.SaveCommand.ExecuteAsync(null);
        AssertRows("Banco", "Itaú");
        Assert.Equal("Itaú", _main.SelectedRow?.Name);

        Select(_main.Rows[0].Id);
        Assert.IsType<FolderDetailViewModel>(_main.CurrentPane).EditCommand.Execute(null);
        await SaveFolderAsync("Bancos");
        AssertRows("Bancos", "Itaú");

        var detail = Assert.IsType<FolderDetailViewModel>(_main.CurrentPane);
        detail.AskDeleteCommand.Execute(null);
        Assert.True(detail.IsConfirmingDelete);
        Assert.Single(await _vault.ListFoldersAsync());
        await detail.DeleteCommand.ExecuteAsync(null);
        AssertRows("Itaú");
        Assert.IsType<WelcomeViewModel>(_main.CurrentPane);
    }

    [Fact]
    public async Task Edit_ChoosesFolder_MovesPasswordAndOpensTheFolder()
    {
        await AddFolderAsync("Bancos");
        var detail = await OpenDetailAsync();
        detail.EditCommand.Execute(null);
        var form = Assert.IsType<EditEntryViewModel>(_main.CurrentPane);
        Assert.Equal(["Nenhuma pasta", "Bancos"], form.Folders.Select(choice => choice.Name));
        Assert.Null(form.SelectedFolder.Id);

        form.SelectedFolder = form.Folders[1];
        Assert.False(form.NeedsCurrentKey);
        await form.SaveCommand.ExecuteAsync(null);

        AssertRows("Bancos", "Gmail");
        Assert.Equal("Gmail", _main.SelectedRow?.Name);
    }

    [Fact]
    public async Task ToggleTheme_WhilePasswordIsRevealed_ChangesOnlyTheTheme()
    {
        var detail = await OpenDetailAsync();
        await RevealAsync(detail);

        _main.ToggleThemeCommand.Execute(null);

        Assert.True(_theme.IsDark);
        Assert.Equal("Usar modo claro", _main.ThemeActionText);
        Assert.True(detail.IsRevealed);
        Assert.Same(detail, _main.CurrentPane);
    }

    [Fact]
    public void ErrorMessages_EveryVaultRule_HasAMessage() =>
        Assert.All(
            Enum.GetValues<Domain.VaultRule>(),
            rule => Assert.False(string.IsNullOrWhiteSpace(ErrorMessages.For(new Domain.VaultRuleException(rule)))));

    private async Task<EntryDetailViewModel> OpenDetailAsync()
    {
        var entry = _vault.Add("Gmail", "S3nha!", Key);
        await _main.LoadAsync();
        Select(entry.Id);
        return Assert.IsType<EntryDetailViewModel>(_main.CurrentPane);
    }

    private async Task<Application.Dtos.FolderDto> AddFolderAsync(string name, params string[] passwords)
    {
        var folder = await _vault.CreateFolderAsync(name);

        foreach (var description in passwords)
        {
            _vault.Add(description, "S3nha!", Key, folder.Id);
        }

        return folder;
    }

    private void Select(Guid id) => _main.SelectedRow = _main.Rows.Single(row => row.Id == id);

    private void Toggle(Guid folderId) =>
        _main.ToggleFolderCommand.Execute(_main.Rows.OfType<FolderRow>().Single(row => row.Id == folderId));

    private void AssertRows(params string[] names) => Assert.Equal(names, _main.Rows.Select(row => row.Name));

    private Task SaveFolderAsync(string name)
    {
        var form = Assert.IsType<FolderFormViewModel>(_main.CurrentPane);
        form.Name = name;
        return form.SaveCommand.ExecuteAsync(null);
    }

    private Task SaveTipAsync(string description, string text)
    {
        var form = Assert.IsType<TipFormViewModel>(_main.CurrentPane);
        (form.Description, form.Text) = (description, text);
        return form.SaveCommand.ExecuteAsync(null);
    }

    private static Task RevealAsync(EntryDetailViewModel detail)
    {
        detail.Key = Key;
        return detail.RevealCommand.ExecuteAsync(null);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 500 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "The expected state was not reached in time.");
    }
}
