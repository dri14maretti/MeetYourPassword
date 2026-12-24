using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MeetYourPassword.Desktop.ViewModels;

namespace MeetYourPassword.Desktop.Views;

public partial class MainWindow : Window
{
    private const int DarkCaptionAttribute = 20;
    private const int CaptionColorAttribute = 35;

    // The dragged object carries no data, so nothing about the vault can be dropped on another application.
    private const string DragFormat = "MeetYourPassword.Row";
    private const double ScrollEdge = 28;
    private const int ScrollIntervalMilliseconds = 90;

    private readonly MainViewModel _viewModel;
    private VaultRow? _pressedRow;
    private Point _pressedAt;
    private long _lastScroll;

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

    /// <summary>A password opens when the button is released, so dragging it keeps what is open on the right.</summary>
    private void OnRowPress(object sender, MouseButtonEventArgs e)
    {
        _pressedRow = (e.OriginalSource as FrameworkElement)?.DataContext as VaultRow;
        _pressedAt = e.GetPosition(this);
        e.Handled = _pressedRow is EntryRow;
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        // Releasing the button after a cancelled drag is not a click.
        var pressed = _pressedRow;
        _pressedRow = null;

        switch ((e.OriginalSource as FrameworkElement)?.DataContext)
        {
            case FolderRow row when row == pressed:
                _viewModel.ToggleFolderCommand.Execute(row);
                break;
            case EntryRow row when row == pressed:
                (((ListBox)sender).ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem)?.Focus();
                _viewModel.SelectedRow = row;
                break;
        }
    }

    private void OnRowDrag(object sender, MouseEventArgs e)
    {
        if (_pressedRow is not EntryRow row)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _pressedRow = null;
            return;
        }

        var distance = e.GetPosition(this) - _pressedAt;

        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _pressedRow = null;
        _viewModel.StartDrag(row);

        try
        {
            // Returns when the button is released or Esc is pressed.
            DragDrop.DoDragDrop((ListBox)sender, new DataObject(DragFormat, string.Empty), DragDropEffects.Move);
        }
        finally
        {
            _viewModel.EndDrag();
        }
    }

    private void OnDragOverList(object sender, DragEventArgs e)
    {
        var list = (ListBox)sender;
        ScrollNearEdge(list, e.GetPosition(list).Y);
        ShowDropEffect(e, RowAt(list, e));
    }

    private void OnDragOutside(object sender, DragEventArgs e) => ShowDropEffect(e, over: null);

    private void OnDragLeave(object sender, DragEventArgs e) => _viewModel.LeaveDropTarget();

    private async void OnDropOnList(object sender, DragEventArgs e)
    {
        e.Handled = true;
        await DropAsync(RowAt((ListBox)sender, e));
    }

    private async void OnDropOutside(object sender, DragEventArgs e)
    {
        e.Handled = true;
        await DropAsync(over: null);
    }

    private async Task DropAsync(VaultRow? over)
    {
        // Moving fills the list again, which would scroll it back to the top.
        var scroll = FindScrollViewer(RowList);
        var offset = scroll?.VerticalOffset ?? 0;
        await _viewModel.DropAsync(over);
        scroll?.ScrollToVerticalOffset(offset);
    }

    private void ShowDropEffect(DragEventArgs e, VaultRow? over)
    {
        e.Effects = _viewModel.DragOver(over) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>The row at the height of the pointer, or null below the last one.</summary>
    private static VaultRow? RowAt(ListBox list, DragEventArgs e)
    {
        var point = new Point(list.ActualWidth / 2, e.GetPosition(list).Y);

        // The gap between two rows belongs to the row above it.
        return Hit(point) ?? Hit(point - new Vector(0, 3));

        VaultRow? Hit(Point at) => (list.InputHitTest(at) as FrameworkElement)?.DataContext as VaultRow;
    }

    /// <summary>Windows does not turn the mouse wheel during a drag, so a long list scrolls at its edges.</summary>
    private void ScrollNearEdge(ListBox list, double y)
    {
        var isAtTop = y < ScrollEdge;

        if ((!isAtTop && y < list.ActualHeight - ScrollEdge)
            || Environment.TickCount64 - _lastScroll < ScrollIntervalMilliseconds)
        {
            return;
        }

        _lastScroll = Environment.TickCount64;
        var scroll = FindScrollViewer(list);

        if (isAtTop)
        {
            scroll?.LineUp();
        }
        else
        {
            scroll?.LineDown();
        }
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);

            if ((child as ScrollViewer ?? FindScrollViewer(child)) is { } found)
            {
                return found;
            }
        }

        return null;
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
