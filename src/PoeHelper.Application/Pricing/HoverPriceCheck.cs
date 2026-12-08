using System.Diagnostics;
using PoeHelper.Application.Ports;

namespace PoeHelper.Application.Pricing;

public enum HoverStatus { Disabled, NoGame, CursorOutside, NoHeader, NoPrices, Read }

public sealed record HoverUpdate(GameView? Game, TooltipHeaderRead? Header, PriceAnswer? Answer, ReadTiming? Timing, HoverStatus Status);

// Passive mode: while the game is in front, about 15 times a second reads the tooltip header under the cursor and prices it.
// Runs on a background thread; Updated is raised on it.
public sealed class HoverPriceCheck : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(66);

    private readonly PriceCatalog _prices;
    private readonly ITooltipSource _tooltips;
    private readonly ILogger<HoverPriceCheck> _log;
    private readonly CancellationTokenSource _cts = new();
    private readonly HoverStats _stats = new();
    private string? _lastLogged;

    public HoverPriceCheck(PriceCatalog prices, ITooltipSource tooltips, ILogger<HoverPriceCheck> log)
    {
        _prices = prices;
        _tooltips = tooltips;
        _log = log;
    }

    public event Action<HoverUpdate>? Updated;

    public bool Enabled { get; set; } = true;

    public string Performance { get; private set; } = "";

    public void Start() => _ = Task.Run(() => RunAsync(_cts.Token));

    public void Dispose() => _cts.Cancel();

    private async Task RunAsync(CancellationToken ct)
    {
        _log.LogInformation("Hover price check started");
        while (!ct.IsCancellationRequested)
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                await TickAsync();
            }
            catch (Exception e)
            {
                _log.LogError(e, "Hover tick failed");
                _tooltips.Reset();
                await Pause(TimeSpan.FromSeconds(1), ct);
            }
            var left = Interval - Stopwatch.GetElapsedTime(started);
            if (left > TimeSpan.Zero)
                await Pause(left, ct);
        }
        _tooltips.Dispose();
    }

    private static Task Pause(TimeSpan delay, CancellationToken ct) =>
        Task.Delay(delay, ct).ContinueWith(_ => { }, TaskScheduler.Default);

    private async Task TickAsync()
    {
        var game = _tooltips.FocusedGame();
        if (!Enabled || game == null)
        {
            _stats.Idle();
            Publish(new HoverUpdate(game, null, null, null, Enabled ? HoverStatus.NoGame : HoverStatus.Disabled));
            return;
        }
        var (x, y) = _tooltips.Cursor();
        var bounds = game.Bounds;
        if (x < bounds.Left || y < bounds.Top || x >= bounds.Right || y >= bounds.Bottom)
        {
            Publish(new HoverUpdate(game, null, null, null, HoverStatus.CursorOutside));
            return;
        }
        if (await _tooltips.ScanAsync(game, x - bounds.Left, y - bounds.Top) is not { } scan)
            return;

        var header = scan.Header;
        var query = _prices.Query(game.Game);
        var answer = header != null && query != null ? query.Passive(header.Rarity, header.Lines) : null;
        _stats.Add(scan.Timing, header?.FromCache == true);
        LogIfNew(header, answer, query, scan.Timing);
        PublishStats();
        var status = header == null ? HoverStatus.NoHeader : query == null ? HoverStatus.NoPrices : HoverStatus.Read;
        Publish(new HoverUpdate(game, header, answer, scan.Timing, status));
    }

    private void Publish(HoverUpdate update) => Updated?.Invoke(update);

    private void LogIfNew(TooltipHeaderRead? header, PriceAnswer? answer, PriceQuery? query, ReadTiming timing)
    {
        var key = header == null ? null : $"{header.Rarity}: {string.Join(" | ", header.Lines)}";
        if (key == null || key == _lastLogged)
            return;
        _lastLogged = key;
        var price = answer != null && query != null ? query.Format(answer) : "—";
        _log.LogInformation("Header '{Header}' -> {Price}; {Timing}", key, price, timing.Details);
    }

    private void PublishStats()
    {
        if (!_stats.Due)
            return;
        Performance = _stats.Summary();
        _log.LogInformation("Performance: {Performance}", Performance);
        _stats.Reset();
    }
}
