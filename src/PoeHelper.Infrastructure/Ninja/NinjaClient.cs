using System.Diagnostics;
using System.Text.Json;
using PoeHelper.Infrastructure.Http;

namespace PoeHelper.Infrastructure.Ninja;

// poe.ninja endpoints (checked 2026-12), {game} is poe1 or poe2:
// {game}/api/data/index-state - leagues;
// {game}/api/economy/exchange/current/overview?league=&type= - exchange items (items + lines.primaryValue);
// {game}/api/economy/stash/current/item/overview?league=&type= - uniques and gems (lines.chaosValue / primaryValue).
public static class NinjaClient
{
    private static readonly HttpClient Http = HttpClients.Create(TimeSpan.FromSeconds(30));

    private static string BaseUrl(NinjaGame game) => $"https://poe.ninja/{game.Id}/api/";

    public static async Task<IReadOnlyList<string>> LeaguesAsync(NinjaGame game) =>
        ParseLeagues(await Http.GetStringAsync(BaseUrl(game) + "data/index-state"));

    public static IReadOnlyList<string> ParseLeagues(string indexStateJson)
    {
        using var doc = JsonDocument.Parse(indexStateJson);
        return doc.RootElement.GetProperty("economyLeagues").EnumerateArray()
            .Where(l => !(l.TryGetProperty("isPrivate", out var p) && p.ValueKind == JsonValueKind.True))
            .Select(l => l.GetProperty("name").GetString()!)
            .ToList();
    }

    // The current temporary softcore league; between leagues only Standard and Hardcore are listed, then Standard.
    public static string? CurrentLeague(IEnumerable<string> leagues)
    {
        var list = leagues as IReadOnlyCollection<string> ?? leagues.ToList();
        return list.FirstOrDefault(n => n != "Standard" && !IsHardcore(n)) ?? list.FirstOrDefault(n => n == "Standard");
    }

    public static bool IsHardcore(string league) =>
        league.Contains("Hardcore", StringComparison.OrdinalIgnoreCase) || league.StartsWith("HC ", StringComparison.Ordinal);

    public static async Task<string> CurrentLeagueAsync(NinjaGame game) =>
        CurrentLeague(await LeaguesAsync(game)) ?? throw new InvalidOperationException($"poe.ninja has no current {game.Title} league");

    public static async Task<(PriceIndex Index, string Info)> LoadAsync(NinjaGame game, string league, string cacheDir, TimeSpan maxAge, bool offline)
    {
        var dir = Path.Combine(cacheDir, game.Id, league);
        Directory.CreateDirectory(dir);
        var sw = Stopwatch.StartNew();
        var fromNetwork = 0;
        using var gate = new SemaphoreSlim(4);

        async Task<(string Kind, string Type, string? Json)> Fetch(string kind, string type)
        {
            var file = Path.Combine(dir, $"{kind}-{type}.json");
            if (File.Exists(file) && (offline || DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < maxAge))
                return (kind, type, await File.ReadAllTextAsync(file));
            if (offline)
                return (kind, type, null);

            var url = kind == "exchange"
                ? $"{BaseUrl(game)}economy/exchange/current/overview?league={Uri.EscapeDataString(league)}&type={type}"
                : $"{BaseUrl(game)}economy/stash/current/item/overview?league={Uri.EscapeDataString(league)}&type={type}";
            await gate.WaitAsync();
            try
            {
                var json = await Http.GetStringAsync(url);
                await File.WriteAllTextAsync(file, json);
                Interlocked.Increment(ref fromNetwork);
                return (kind, type, json);
            }
            catch (HttpRequestException)
            {
                return (kind, type, null);
            }
            finally
            {
                gate.Release();
            }
        }

        // Order matters: core rates come from the exchange, before uniques.
        var loaded = await Task.WhenAll(
            game.ExchangeTypes.Select(t => Fetch("exchange", t)).Concat(game.StashTypes.Select(t => Fetch("stash", t))));
        var downloadMs = sw.Elapsed.TotalMilliseconds;

        var index = new PriceIndex(game);
        foreach (var (kind, type, json) in loaded.Where(l => l.Json != null))
        {
            if (kind == "exchange")
                index.AddExchange(type, json!);
            else
                index.AddStash(type, json!);
        }
        index.Freeze();

        var info = $"{game.Title}, league {league}: {loaded.Count(l => l.Json != null)}/{loaded.Length} sections " +
                   $"({fromNetwork} downloaded, {loaded.Count(l => l.Json != null) - fromNetwork} cached), {index.EntryCount} entries, " +
                   $"{index.UniqueNames.Count} uniques, {index.GemNames.Count} gems, {index.ExchangeNames.Count} exchange, " +
                   $"1 div = {index.DivineValue:0} {game.SmallSymbol}; download {downloadMs:0} ms, index {sw.Elapsed.TotalMilliseconds - downloadMs:0} ms";
        return (index, info);
    }

}
