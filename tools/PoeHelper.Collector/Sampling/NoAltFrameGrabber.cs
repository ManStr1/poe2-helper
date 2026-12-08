using System.Diagnostics;

namespace PoeHelper.Collector.Sampling;

// Waits until Ctrl and Alt are released and takes the same tooltip again, as the hover mode sees it.
internal sealed class NoAltFrameGrabber(WindowCapture capture, TimeSpan frameTimeout)
{
    public const int CursorTolerancePx = 4;

    private static readonly TimeSpan ModifierReleaseTimeout = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan TooltipRerenderDelay = TimeSpan.FromMilliseconds(60);

    public async Task<(CapturedFrame? Frame, double? ReleasedMs)> GrabAsync(Native.POINT cursor, long triggerTimestamp)
    {
        while (Native.IsKeyDown(Native.VK_CONTROL) || Native.IsKeyDown(Native.VK_MENU))
        {
            if (Stopwatch.GetElapsedTime(triggerTimestamp) > ModifierReleaseTimeout)
                return (null, null);
            await Task.Delay(10);
        }

        var releasedMs = Math.Round(Stopwatch.GetElapsedTime(triggerTimestamp).TotalMilliseconds, 1);
        await Task.Delay(TooltipRerenderDelay);
        var frame = await capture.GrabAsync(frameTimeout);
        Native.GetCursorPos(out var now);
        if (frame != null && !IsNear(now, cursor.X, cursor.Y))
        {
            frame.Dispose();
            frame = null;
        }
        return (frame, releasedMs);
    }

    public static bool IsNear(Native.POINT cursor, int x, int y) =>
        Math.Abs(cursor.X - x) <= CursorTolerancePx && Math.Abs(cursor.Y - y) <= CursorTolerancePx;
}
