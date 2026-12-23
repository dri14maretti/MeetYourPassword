using CommunityToolkit.Mvvm.ComponentModel;

namespace MeetYourPassword.Desktop.ViewModels;

/// <summary>Content of the right side of the window. Secrets typed or shown in it die when it closes.</summary>
public abstract partial class PaneViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    protected bool IsClosed { get; private set; }

    public void Close()
    {
        IsClosed = true;
        ForgetSecrets();
    }

    protected abstract void ForgetSecrets();

    protected async Task RunAsync(Func<Task> action)
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            await action();
        }
        catch (Exception exception) when (ErrorMessages.For(exception) is not null)
        {
            ErrorMessage = ErrorMessages.For(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
