using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MeetYourPassword.Desktop.ViewModels;

namespace MeetYourPassword.Desktop.Views;

public partial class MainWindow : Window
{
    private const int DarkCaptionAttribute = 20;
    private const int CaptionColorAttribute = 35;

    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsDark))
            {
                PaintTitleBar();
            }
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        PaintTitleBar();
    }

    private void PaintTitleBar()
    {
        var handle = new WindowInteropHelper(this).Handle;
        var isDark = _viewModel.IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, DarkCaptionAttribute, in isDark, sizeof(int));

        // Windows 11 paints the title bar in this color. Older versions ignore the call.
        var color = ((SolidColorBrush)Background).Color;
        var colorRef = color.R | (color.G << 8) | (color.B << 16);
        _ = DwmSetWindowAttribute(handle, CaptionColorAttribute, in colorRef, sizeof(int));
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: FolderRow row })
        {
            _viewModel.ToggleFolderCommand.Execute(row);
        }
    }

    /// <summary>On a folder, right opens, left closes, and Enter or space does either.</summary>
    private void OnRowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is not FrameworkElement { DataContext: FolderRow row } || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        var toggles = e.Key switch
        {
            Key.Enter or Key.Space => true,
            Key.Right => !row.IsExpanded,
            Key.Left => row.IsExpanded,
            _ => false,
        };

        if (toggles)
        {
            _viewModel.ToggleFolderCommand.Execute(row);
            e.Handled = true;
        }
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        if (WindowState == WindowState.Minimized)
        {
            _viewModel.HideSecrets();
        }
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);
}
