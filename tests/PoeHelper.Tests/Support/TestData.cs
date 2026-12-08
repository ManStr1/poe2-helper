using System.Collections.Concurrent;

namespace PoeHelper.Tests.Support;

public static class TestData
{
    private static readonly DateTime FetchedAt = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ConcurrentDictionary<string, ModPool> ModPools = new();
    private static readonly ConcurrentDictionary<FarmItemKind, FarmModPool> FarmPools = new();
    private static readonly Lazy<PriceIndex> Poe2Index = new(LoadPoe2Prices);
    private static readonly Lazy<TradeStats> Poe2Stats = new(() => TradeStats.Parse(File.ReadAllText(PathOf("trade", "poe2-stats.json"))));

    public static string PathOf(params string[] parts) =>
        Path.Combine([AppContext.BaseDirectory, "Fixtures", .. parts]);

    public static ModPool ModPool(string page) =>
        ModPools.GetOrAdd(page, p => Poe2DbModParser.Parse(p, File.ReadAllText(PathOf("poe2db", p + ".json")), FetchedAt));

    public static IEnumerable<string> ModPoolPages() =>
        Directory.GetFiles(PathOf("poe2db"), "*.json").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal)!;

    public static FarmModPool FarmPool(FarmItemKind kind) =>
        FarmPools.GetOrAdd(kind, k => Poe2DbFarmMods.Parse(k, File.ReadAllText(PathOf("poe2db", Poe2DbFarmMods.PageOf(k) + ".farm.html")), FetchedAt));

    public static PriceIndex Poe2Prices => Poe2Index.Value;

    public static TradeStats Poe2TradeStats => Poe2Stats.Value;

    public static double? Price(string name) =>
        Poe2Prices.ByName(name).Where(e => e.IsExchange).Select(e => (double?)e.Value).FirstOrDefault();

    public static IReadOnlyList<(string Name, string Text)> Items(string game) =>
        Directory.GetFiles(PathOf("items", game), "*.txt")
            .Order(StringComparer.Ordinal)
            .Select(f => (Path.GetFileNameWithoutExtension(f), File.ReadAllText(f)))
            .ToList();

    private static PriceIndex LoadPoe2Prices()
    {
        var game = NinjaGame.Poe2;
        var index = new PriceIndex(game);
        foreach (var type in game.ExchangeTypes)
            if (File.Exists(PathOf("ninja", "poe2", $"exchange-{type}.json")))
                index.AddExchange(type, File.ReadAllText(PathOf("ninja", "poe2", $"exchange-{type}.json")));
        foreach (var type in game.StashTypes)
            if (File.Exists(PathOf("ninja", "poe2", $"stash-{type}.json")))
                index.AddStash(type, File.ReadAllText(PathOf("ninja", "poe2", $"stash-{type}.json")));
        index.Freeze();
        return index;
    }
}
