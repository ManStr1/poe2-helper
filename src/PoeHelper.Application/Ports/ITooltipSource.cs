namespace PoeHelper.Application.Ports;

public sealed record GameView(string Game, ScreenRect Bounds);

public sealed record TooltipHeaderRead(ScreenRect OnScreen, string Rarity, IReadOnlyList<string> Lines, bool FromCache);

public sealed record ReadTiming(double GrabMs, double ReadMs, string Details);

public sealed record TooltipScan(TooltipHeaderRead? Header, ReadTiming Timing);

public interface ITooltipSource : IDisposable
{
    GameView? FocusedGame();

    (int X, int Y) Cursor();

    // Null when the game window produced no frame in time.
    Task<TooltipScan?> ScanAsync(GameView game, int cursorX, int cursorY);

    void Reset();
}
