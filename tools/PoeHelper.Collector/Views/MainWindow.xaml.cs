using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PoeHelper.Collector.Views;

internal sealed partial class MainWindow : Window
{
    private readonly CollectorViewModel _viewModel;
    private readonly DispatcherTimer _watchTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly GuideOverlay _overlay = new();
    private HwndSource? _hwndSource;

    public MainWindow(CollectorViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        viewModel.PropertyChanged += OnViewModelChanged;
        viewModel.Reported += OnReported;
        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(hwnd);
        _hwndSource.AddHook(WndProc);
        if (!Native.AddClipboardFormatListener(hwnd))
            throw new InvalidOperationException($"AddClipboardFormatListener failed with {Marshal.GetLastWin32Error()}");

        _viewModel.Start();
        _overlay.ShowStep(_viewModel.Step);
        _watchTimer.Tick += (_, _) => PlaceOverlay(_viewModel.WatchGameWindow());
        _watchTimer.Start();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _watchTimer.Stop();
        _overlay.Close();
        if (_hwndSource != null)
            Native.RemoveClipboardFormatListener(_hwndSource.Handle);
        _viewModel.Dispose();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_CLIPBOARDUPDATE)
        {
            _ = _viewModel.OnClipboardUpdateAsync(Stopwatch.GetTimestamp());
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CollectorViewModel.Step))
            _overlay.ShowStep(_viewModel.Step);
    }

    private void PlaceOverlay(GameWindow? game)
    {
        var position = _viewModel.OverlayPosition;
        if (game == null || position == OverlayPosition.Off || Native.IsIconic(game.Hwnd))
        {
            if (_overlay.IsVisible)
                _overlay.Hide();
            return;
        }

        if (!_overlay.IsVisible)
            _overlay.Show();
        _overlay.PlaceOver(game.Bounds, position);
    }

    private void OnReported(Report report)
    {
        if (report.OverlayMessage != null)
            _overlay.ShowResult(report.OverlayMessage, OverlayColor(report.Severity), autoHide: report.Severity == Severity.Ok);
        if (report.Beep)
            Native.MessageBeep(report.Severity == Severity.Ok ? Native.MB_OK : Native.MB_ICONHAND);
    }

    private static Color OverlayColor(Severity severity) => severity switch
    {
        Severity.Ok => Color.FromRgb(0x81, 0xC7, 0x84),
        Severity.Warning => Color.FromRgb(0xFF, 0xB7, 0x4D),
        _ => Color.FromRgb(0xE5, 0x73, 0x73),
    };
}
