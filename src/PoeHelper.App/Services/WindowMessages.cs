using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;

namespace PoeHelper.App.Services;

// Win32 messages of the main window: clipboard updates (Ctrl+Alt+C in the game) and global hotkeys.
public sealed class WindowMessages(ILogger<WindowMessages> log) : IDisposable
{
    private readonly Dictionary<int, Action> _hotkeys = new();
    private HwndSource? _source;

    public event Action<long>? ClipboardUpdated;

    public bool IsAttached => _source != null;

    public void Attach(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(hwnd);
        _source.AddHook(WndProc);
        if (!Native.AddClipboardFormatListener(hwnd))
            log.LogError("AddClipboardFormatListener failed with {Error}: Ctrl+Alt+C will not work", Marshal.GetLastWin32Error());
    }

    public bool RegisterHotKey(int id, uint modifiers, uint key, Action pressed)
    {
        if (_source == null || !Native.RegisterHotKey(_source.Handle, id, modifiers, key))
            return false;
        _hotkeys[id] = pressed;
        return true;
    }

    public void UnregisterHotKey(int id)
    {
        if (_source != null && _hotkeys.Remove(id))
            Native.UnregisterHotKey(_source.Handle, id);
    }

    public void Dispose()
    {
        if (_source == null)
            return;
        foreach (var id in _hotkeys.Keys.ToList())
            UnregisterHotKey(id);
        Native.RemoveClipboardFormatListener(_source.Handle);
        _source.RemoveHook(WndProc);
        _source = null;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_CLIPBOARDUPDATE)
            ClipboardUpdated?.Invoke(Stopwatch.GetTimestamp());
        else if (msg == Native.WM_HOTKEY && _hotkeys.TryGetValue((int)wParam.ToInt64(), out var pressed))
        {
            pressed();
            handled = true;
        }
        return IntPtr.Zero;
    }
}
