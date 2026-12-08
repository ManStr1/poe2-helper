using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PoeHelper.Collector.Input;

// Observes keys without blocking them: remembers when Ctrl+(Alt+)C was pressed and reports F8 / F9 / F10.
internal sealed class KeyboardHook : IDisposable
{
    private static readonly uint[] HotkeyCodes = [Native.VK_F8, Native.VK_F9, Native.VK_F10];
    private static readonly TimeSpan CopyKeyWindow = TimeSpan.FromSeconds(2);

    private readonly Native.LowLevelKeyboardProc _proc;
    private readonly HashSet<uint> _pressed = [];
    private IntPtr _hook;

    private long _lastCopyTimestamp;
    private bool _lastCopyAdvanced;

    // Raised on the UI thread inside the hook callback: handlers must return quickly.
    public event Action<uint>? HotkeyPressed;

    public KeyboardHook()
    {
        _proc = Callback;
        _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public CopyTiming? CopyBefore(long timestamp)
    {
        if (_lastCopyTimestamp == 0)
            return null;
        var elapsed = Stopwatch.GetElapsedTime(_lastCopyTimestamp, timestamp);
        return elapsed >= TimeSpan.Zero && elapsed <= CopyKeyWindow
            ? new CopyTiming(Math.Round(elapsed.TotalMilliseconds, 1), _lastCopyAdvanced)
            : null;
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = (int)wParam.ToInt64();
            var data = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            var isDown = message is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;

            if (isDown && data.vkCode == Native.VK_C && Native.IsKeyDown(Native.VK_CONTROL))
            {
                _lastCopyTimestamp = Stopwatch.GetTimestamp();
                _lastCopyAdvanced = (data.flags & Native.LLKHF_ALTDOWN) != 0 || Native.IsKeyDown(Native.VK_MENU);
            }
            else if (HotkeyCodes.Contains(data.vkCode))
            {
                // Key auto-repeat is not a new press.
                if (isDown && _pressed.Add(data.vkCode))
                    HotkeyPressed?.Invoke(data.vkCode);
                else if (!isDown)
                    _pressed.Remove(data.vkCode);
            }
        }

        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook == IntPtr.Zero)
            return;
        Native.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }
}
