using System.Runtime.InteropServices;
using System.Text;

namespace PoeHelper.Infrastructure.Capture;

public sealed record GameWindow(IntPtr Hwnd, string Game, string Title, string? ExePath, Native.RECT Bounds)
{
    private const string PoeWindowClass = "POEWindowClass";

    public int Width => Bounds.Right - Bounds.Left;
    public int Height => Bounds.Bottom - Bounds.Top;
    public ScreenRect Screen => ScreenRect.FromEdges(Bounds.Left, Bounds.Top, Bounds.Right, Bounds.Bottom);

    public static GameWindow? FromForeground() => From(Native.GetForegroundWindow());

    // Found by window class, even when the game is not in the foreground.
    public static GameWindow? Find() => From(Native.FindWindow(PoeWindowClass, null));

    public static GameWindow? From(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return null;

        var exePath = GetExePath(hwnd);
        var exeName = exePath is null ? "" : Path.GetFileName(exePath);
        var isPoe = GetClassName(hwnd) == PoeWindowClass
                    || exeName.StartsWith("PathOfExile", StringComparison.OrdinalIgnoreCase);
        if (!isPoe)
            return null;

        var title = GetTitle(hwnd);
        return new GameWindow(hwnd, DetectGame(title, exePath), title, exePath, GetBounds(hwnd));
    }

    private static string DetectGame(string title, string? exePath)
    {
        const string poe2 = "Path of Exile 2";
        var isPoe2 = title.Contains(poe2, StringComparison.OrdinalIgnoreCase)
                     || (exePath?.Contains(poe2, StringComparison.OrdinalIgnoreCase) ?? false);
        return isPoe2 ? "poe2" : "poe1";
    }

    private static string GetClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        _ = Native.GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetTitle(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        _ = Native.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string? GetExePath(IntPtr hwnd)
    {
        _ = Native.GetWindowThreadProcessId(hwnd, out var pid);
        var process = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (process == IntPtr.Zero)
            return null;
        try
        {
            var sb = new StringBuilder(1024);
            var size = (uint)sb.Capacity;
            return Native.QueryFullProcessImageName(process, 0, sb, ref size) ? sb.ToString() : null;
        }
        finally
        {
            Native.CloseHandle(process);
        }
    }

    private static Native.RECT GetBounds(IntPtr hwnd)
    {
        var hr = Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS,
            out var rect, Marshal.SizeOf<Native.RECT>());
        return hr == 0 ? rect : default;
    }
}
