using System.Diagnostics;
using PoeHelper.Application.Ports;
using PoeHelper.Infrastructure.Recognition;

namespace PoeHelper.Infrastructure.Capture;

public sealed class GameTooltipSource(HeaderOcr ocr) : ITooltipSource
{
    private static readonly TimeSpan GrabTimeout = TimeSpan.FromMilliseconds(150);

    private readonly WindowCapture _capture = new();
    private readonly TooltipReader _reader = new(ocr);
    private IntPtr _hwnd;

    public GameView? FocusedGame()
    {
        if (GameWindow.FromForeground() is not { } game)
            return null;
        _hwnd = game.Hwnd;
        return new GameView(game.Game, game.Screen);
    }

    public (int X, int Y) Cursor()
    {
        Native.GetCursorPos(out var cursor);
        return (cursor.X, cursor.Y);
    }

    public async Task<TooltipScan?> ScanAsync(GameView game, int cursorX, int cursorY)
    {
        _capture.Start(_hwnd);
        var grabStarted = Stopwatch.GetTimestamp();
        using var frame = await _capture.GrabAsync(GrabTimeout);
        var grabMs = Stopwatch.GetElapsedTime(grabStarted).TotalMilliseconds;
        if (frame == null)
            return null;
        var timings = new ReadTimings();
        var header = await _reader.ReadAsync(frame.Bitmap, cursorX, cursorY, timings);
        var read = header == null ? null
            : new TooltipHeaderRead(header.Header.Offset(game.Bounds.Left, game.Bounds.Top), header.Rarity, header.Lines, header.FromCache);
        return new TooltipScan(read, new ReadTiming(grabMs, timings.Total, timings.ToString()));
    }

    public void Reset() => _capture.Stop();

    public void Dispose() => _capture.Dispose();
}
