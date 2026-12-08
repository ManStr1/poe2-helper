using System.Windows;

namespace PoeHelper.App.Services;

// Position and size as at the last close, if the window still reaches a screen; otherwise the height fits the
// home tab (no scrolling) but not more than the screen, and the window resizes freely after that.
public static class WindowPlacement
{
    public static void Restore(Window window, AppSettings settings)
    {
        if (settings.Window is { } r && IsOnScreen(r))
        {
            window.SizeToContent = SizeToContent.Manual;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            (window.Left, window.Top, window.Width, window.Height) = (r.Left, r.Top, r.Width, r.Height);
            if (settings.WindowMaximized)
                window.WindowState = WindowState.Maximized;
            return;
        }
        window.MaxHeight = SystemParameters.WorkArea.Height;
        window.ContentRendered += (_, _) =>
        {
            window.SizeToContent = SizeToContent.Manual;
            window.MaxHeight = double.PositiveInfinity;
        };
    }

    public static void Save(Window window)
    {
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight)
            : window.RestoreBounds;
        if (!bounds.IsEmpty)
            AppSettings.SaveWindow(bounds, window.WindowState == WindowState.Maximized);
    }

    // The title bar (top 40 DIP) is visible on some screen at least 100×40, so the window can be grabbed.
    private static bool IsOnScreen(Rect r)
    {
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var title = Rect.Intersect(screen, new Rect(r.Left, r.Top, r.Width, 40));
        return !title.IsEmpty && title.Width >= 100 && title.Height >= 40;
    }
}
