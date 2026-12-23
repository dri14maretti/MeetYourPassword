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

        _main.SelectedEntry = other;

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

        _main.SelectedEntry = other;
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

        Assert.Equal("Gmail", _main.SelectedEntry?.Description);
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
        Assert.Equal("Cartão São João", Assert.Single(_main.Entries).Description);

        _main.SearchText = string.Empty;
        Assert.Same(detail, _main.CurrentPane);
        Assert.Equal(detail.Entry, _main.SelectedEntry);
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

        Assert.Empty(_main.Entries);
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
        Assert.Equal("Gmail", _main.SelectedEntry?.Description);
        Assert.IsType<EntryDetailViewModel>(_main.CurrentPane);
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
        _main.SelectedEntry = entry;
        return Assert.IsType<EntryDetailViewModel>(_main.CurrentPane);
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
