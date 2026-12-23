using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace MeetYourPassword.Desktop.Services;

public sealed partial class WindowsSecretClipboard : ISecretClipboard
{
    private readonly DispatcherTimer _timer = new();

    // Tells whether the clipboard still holds our copy without keeping the password around.
    private uint? _sequenceNumber;

    public WindowsSecretClipboard() => _timer.Tick += (_, _) => Clear();

    public bool TryCopy(string secret, TimeSpan lifetime)
    {
        var data = new DataObject();
        data.SetText(secret);

        // Documented by Microsoft for password managers: keeps the text out of Win+V history and cloud sync.
        data.SetData("ExcludeClipboardContentFromMonitorProcessing", Dword(0));
        data.SetData("CanIncludeInClipboardHistory", Dword(0));
        data.SetData("CanUploadToCloudClipboard", Dword(0));

        try
        {
            Clipboard.SetDataObject(data, copy: true);
        }
        catch (ExternalException)
        {
            return false;
        }

        _sequenceNumber = GetClipboardSequenceNumber();
        _timer.Stop();
        _timer.Interval = lifetime;
        _timer.Start();
        return true;
    }

    public void Clear()
    {
        _timer.Stop();

        if (_sequenceNumber is null || _sequenceNumber != GetClipboardSequenceNumber())
        {
            _sequenceNumber = null;
            return;
        }

        try
        {
            Clipboard.Clear();
            _sequenceNumber = null;
        }
        catch (ExternalException)
        {
            // Another program holds the clipboard. Try again shortly, because the password is still there.
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Start();
        }
    }

    private static MemoryStream Dword(int value) => new(BitConverter.GetBytes(value));

    [LibraryImport("user32.dll")]
    private static partial uint GetClipboardSequenceNumber();
}
