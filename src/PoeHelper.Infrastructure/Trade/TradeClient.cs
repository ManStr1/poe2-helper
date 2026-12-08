using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PoeHelper.Infrastructure.Http;

namespace PoeHelper.Infrastructure.Trade;

public sealed class TradeUnavailableException(Phrase reason, double waitSeconds = 0) : Exception(reason.ToString())
{
    public Phrase Reason => reason;
    public double WaitSeconds => waitSeconds;
}

public sealed record TradeListing(double Amount, string Currency);

public sealed record TradeSearchResult(string Id, int Total, IReadOnlyList<string> Ids);

// Official pathofexile.com trade without login (checked 2026-12):
// PoE 1: api/trade/search/{league}, api/trade/fetch/{ids}?query=;
// PoE 2: api/trade2/search/poe2/{league}, api/trade2/fetch/{ids}?query=&realm=poe2;
// data/stats - stat ids, data/static - currency names.
// IP limits come from X-Rate-Limit-Ip ("max:period:penalty,..."); search is ~5 per 10 s and 15 per minute.
public sealed class TradeClient(NinjaGame game, string cacheDir)
{
    private const string Root = "https://www.pathofexile.com/api/";
    private static readonly HttpClient Http = HttpClients.Create(TimeSpan.FromSeconds(15));

    private readonly RateLimiter _search = new("5:10:60,15:60:300,30:300:1800");
    private readonly RateLimiter _fetch = new("12:4:10,16:12:300,50:300:300");
    private TradeStats? _stats;
    private Dictionary<string, string>? _currencies;

    public NinjaGame Game => game;

    // Longer waits throw with the wait time instead of blocking.
    public TimeSpan MaxWait { get; init; } = TimeSpan.FromSeconds(12);

    private string Api => Root + (game.Id == "poe2" ? "trade2/" : "trade/");

    public async Task<TradeStats> StatsAsync(CancellationToken ct = default) =>
        _stats ??= TradeStats.Parse(await CachedAsync("stats", "data/stats", ct));

    public async Task<IReadOnlyDictionary<string, string>> CurrenciesAsync(CancellationToken ct = default)
    {
        if (_currencies != null)
            return _currencies;
        using var doc = JsonDocument.Parse(await CachedAsync("static", "data/static", ct));
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var group in doc.RootElement.GetProperty("result").EnumerateArray())
            foreach (var entry in group.GetProperty("entries").EnumerateArray())
                if (entry.TryGetProperty("id", out var id) && entry.TryGetProperty("text", out var text))
                    map.TryAdd(id.GetString()!, text.GetString()!);
        return _currencies = map;
    }

    public async Task<TradeSearchResult> SearchAsync(string league, JsonObject query, CancellationToken ct = default)
    {
        var url = game.Id == "poe2" ? $"{Api}search/poe2/{Uri.EscapeDataString(league)}" : $"{Api}search/{Uri.EscapeDataString(league)}";
        using var content = new StringContent(query.ToJsonString(), Encoding.UTF8, "application/json");
        var json = await SendAsync(_search, () => new HttpRequestMessage(HttpMethod.Post, url) { Content = content }, ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new TradeSearchResult(root.GetProperty("id").GetString()!, root.GetProperty("total").GetInt32(),
            root.GetProperty("result").EnumerateArray().Select(e => e.GetString()!).ToList());
    }

    public async Task<IReadOnlyList<TradeListing>> FetchAsync(TradeSearchResult search, int count, CancellationToken ct = default)
    {
        var ids = string.Join(",", search.Ids.Take(Math.Min(10, count)));
        if (ids.Length == 0)
            return [];
        var url = $"{Api}fetch/{ids}?query={search.Id}" + (game.Id == "poe2" ? "&realm=poe2" : "");
        var json = await SendAsync(_fetch, () => new HttpRequestMessage(HttpMethod.Get, url), ct);
        using var doc = JsonDocument.Parse(json);
        var listings = new List<TradeListing>();
        foreach (var r in doc.RootElement.GetProperty("result").EnumerateArray())
        {
            if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("listing", out var listing)
                || !listing.TryGetProperty("price", out var price) || price.ValueKind != JsonValueKind.Object)
                continue;
            if (price.TryGetProperty("amount", out var amount) && amount.ValueKind == JsonValueKind.Number
                && price.TryGetProperty("currency", out var currency))
                listings.Add(new TradeListing(amount.GetDouble(), currency.GetString()!));
        }
        return listings;
    }

    private async Task<string> SendAsync(RateLimiter limiter, Func<HttpRequestMessage> request, CancellationToken ct)
    {
        var wait = limiter.WaitTime();
        if (wait > MaxWait)
            throw new TradeUnavailableException(Phrase.Of(PhraseKey.TradeRateLimited, wait.TotalSeconds), wait.TotalSeconds);
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait, ct);

        limiter.Record();
        using var message = request();
        using var response = await Http.SendAsync(message, ct);
        limiter.Update(Header(response, "X-Rate-Limit-Ip"), Header(response, "X-Rate-Limit-Ip-State"));
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retry = response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 60;
            limiter.Block(TimeSpan.FromSeconds(retry));
            throw new TradeUnavailableException(Phrase.Of(PhraseKey.TradeRateLimited, retry), retry);
        }
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new TradeUnavailableException(Phrase.Of(PhraseKey.TradeFailed, (int)response.StatusCode, Shorten(body)));
        return body;
    }

    private async Task<string> CachedAsync(string name, string path, CancellationToken ct)
    {
        var file = Path.Combine(cacheDir, $"{game.Id}-{name}.json");
        if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromDays(1))
            return await File.ReadAllTextAsync(file, ct);
        try
        {
            var json = await Http.GetStringAsync(Api + path, ct);
            Directory.CreateDirectory(cacheDir);
            await File.WriteAllTextAsync(file, json, ct);
            return json;
        }
        catch (HttpRequestException) when (File.Exists(file))
        {
            return await File.ReadAllTextAsync(file, ct);
        }
    }

    private static string? Header(HttpResponseMessage r, string name) =>
        r.Headers.TryGetValues(name, out var v) ? string.Join(",", v) : null;

    private static string Shorten(string s) => s.Length > 200 ? s[..200] : s;


    // Tracks our requests against "max:period_s:penalty_s" rules. The server sends rules and state in headers,
    // which also correct the counter (the browser may share the IP).
    private sealed class RateLimiter(string defaults)
    {
        private readonly object _lock = new();
        private readonly List<DateTime> _sent = [];
        private (int Max, int Period)[] _rules = ParseRules(defaults);
        private DateTime _blockedUntil;

        public TimeSpan WaitTime()
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                var wait = _blockedUntil > now ? _blockedUntil - now : TimeSpan.Zero;
                foreach (var (max, period) in _rules)
                {
                    var window = _sent.Where(t => now - t < TimeSpan.FromSeconds(period)).OrderBy(t => t).ToList();
                    // Keep one request in reserve: the server counts too.
                    var allowed = Math.Max(1, max - 1);
                    if (window.Count >= allowed)
                    {
                        var free = window[window.Count - allowed] + TimeSpan.FromSeconds(period) - now;
                        if (free > wait)
                            wait = free;
                    }
                }
                return wait;
            }
        }

        public void Record()
        {
            lock (_lock)
            {
                _sent.Add(DateTime.UtcNow);
                var longest = _rules.Length == 0 ? 0 : _rules.Max(r => r.Period);
                _sent.RemoveAll(t => DateTime.UtcNow - t > TimeSpan.FromSeconds(longest));
            }
        }

        public void Update(string? rules, string? state)
        {
            lock (_lock)
            {
                if (rules != null && ParseRules(rules) is { Length: > 0 } parsed)
                    _rules = parsed;
                if (state == null)
                    return;
                // State is "done:period:penalty_left". Near the limit on the server side the reset time is unknown: wait a full period.
                foreach (var part in state.Split(','))
                {
                    var f = part.Split(':');
                    if (f.Length != 3 || !int.TryParse(f[0], out var done) || !int.TryParse(f[1], out var period)
                        || !int.TryParse(f[2], out var penalty))
                        continue;
                    var until = DateTime.UtcNow + TimeSpan.FromSeconds(penalty);
                    var max = _rules.FirstOrDefault(r => r.Period == period).Max;
                    if (penalty == 0 && max > 0 && done >= max - 1 && _sent.Count(t => DateTime.UtcNow - t < TimeSpan.FromSeconds(period)) < done)
                        until = DateTime.UtcNow + TimeSpan.FromSeconds(period);
                    if (until > _blockedUntil)
                        _blockedUntil = until;
                }
            }
        }

        public void Block(TimeSpan duration)
        {
            lock (_lock)
                _blockedUntil = DateTime.UtcNow + duration;
        }

        private static (int, int)[] ParseRules(string s) => s.Split(',')
            .Select(p => p.Split(':'))
            .Where(f => f.Length == 3 && int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
                                      && int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(f => (int.Parse(f[0], CultureInfo.InvariantCulture), int.Parse(f[1], CultureInfo.InvariantCulture)))
            .ToArray();
    }
}
