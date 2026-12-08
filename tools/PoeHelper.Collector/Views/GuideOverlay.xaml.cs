using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PoeHelper.Collector.Views;

// Click-through and never focused. It does not get into samples: the capture takes the game window only.
internal sealed partial class GuideOverlay : Window
{
    private static readonly TimeSpan SuccessVisibleFor = TimeSpan.FromSeconds(6);

    private readonly DispatcherTimer _resultTimer = new() { Interval = SuccessVisibleFor };
    private Native.RECT _gameBounds;
    private OverlayPosition _position = OverlayPosition.TopCenter;

    public GuideOverlay()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => MakeClickThrough();
        SizeChanged += (_, _) => Reposition();
        _resultTimer.Tick += (_, _) =>
        {
            _resultTimer.Stop();
            ResultText.Visibility = Visibility.Collapsed;
        };
    }

    public void ShowStep(GuideStep step)
    {
        StepHeader.Text = step.Header;
        StepTitle.Text = step.Title;
        StepHint.Text = step.Hint;
        StepHint.Visibility = step.Hint.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        StepKeys.Text = step.Keys;
    }

    // A success hides after a few seconds; warnings and errors stay until the next sample.
    public void ShowResult(string text, Color color, bool autoHide)
    {
        ResultText.Text = text;
        ResultText.Foreground = new SolidColorBrush(color);
        ResultText.Visibility = Visibility.Visible;
        _resultTimer.Stop();
        if (autoHide)
            _resultTimer.Start();
    }

    public void PlaceOver(Native.RECT gameBounds, OverlayPosition position)
    {
        _gameBounds = gameBounds;
        _position = position;
        Reposition();
    }

    private void Reposition()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero || !Native.GetWindowRect(hwnd, out var rect))
            return;

        var width = rect.Right - rect.Left;
        var gameWidth = _gameBounds.Right - _gameBounds.Left;
        var margin = Math.Max(8, (_gameBounds.Bottom - _gameBounds.Top) / 60);
        var x = _position switch
        {
            OverlayPosition.TopLeft => _gameBounds.Left + margin,
            OverlayPosition.TopRight => _gameBounds.Right - width - margin,
            _ => _gameBounds.Left + (gameWidth - width) / 2,
        };
        var y = _gameBounds.Top + margin;
        if (x != rect.Left || y != rect.Top)
            Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    private void MakeClickThrough()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = (long)Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE);
        style |= Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | Native.WS_EX_LAYERED;
        Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, new IntPtr(style));
    }
}
