using System.Text.Json;

namespace PoeHelper.Infrastructure.Ninja;

public static class NinjaPriceParser
{
    private const string ImageHost = "https://web.poecdn.com";

    public static void AddExchange(this PriceIndex index, string type, string json)
    {
        var game = index.Game;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var (primary, rates) = ReadCore(index, root);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var images = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in root.GetProperty("items").EnumerateArray())
        {
            var itemId = item.GetProperty("id").GetString()!;
            names[itemId] = item.GetProperty("name").GetString()!;
            if (Str(item, "image") is { } image)
                images[itemId] = Absolute(image);
        }

        var hasLine = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in root.GetProperty("lines").EnumerateArray())
        {
            var id = line.GetProperty("id").GetString()!;
            if (!names.TryGetValue(id, out var name) || Num(line, "primaryValue") is not { } value)
                continue;
            hasLine.Add(name);
            var volume = Num(line, "volumePrimaryValue") ?? 0;
            var units = value > 0 ? volume / value : 0;
            index.Add(new PriceEntry(name, null, null, null, null, null, false, value * index.PrimaryToSmall, volume, type,
                Trend(line, "sparkline"), units < game.MinUnitsTraded, images.GetValueOrDefault(id)));
        }

        if (root.TryGetProperty("core", out var core) && core.TryGetProperty("items", out var coreItems))
            AddCoreCurrencies(index, type, coreItems, primary, rates, hasLine);
    }

    public static void AddStash(this PriceIndex index, string type, string json)
    {
        var game = index.Game;
        using var doc = JsonDocument.Parse(json);
        ReadCore(index, doc.RootElement);
        foreach (var line in doc.RootElement.GetProperty("lines").EnumerateArray())
        {
            var value = game.SmallUnit == "chaos" && Num(line, "chaosValue") is { } chaos
                ? chaos
                : (Num(line, "primaryValue") ?? 0) * index.PrimaryToSmall;
            var listings = Num(line, "listingCount") ?? 0;
            // poe.ninja returns the same placeholder trend for every PoE 2 stash line.
            var change = game == NinjaGame.Poe2 ? null : Trend(line, "sparkLine");
            index.Add(new PriceEntry(
                Str(line, "name")!, Str(line, "baseType"), Str(line, "variant"),
                (int?)Num(line, "links"), (int?)Num(line, "gemLevel"), (int?)Num(line, "gemQuality"),
                line.TryGetProperty("corrupted", out var c) && c.ValueKind == JsonValueKind.True,
                value, listings, type, change, listings < PriceIndex.MinListings, Str(line, "icon") is { } icon ? Absolute(icon) : null));
        }
    }

    private static void AddCoreCurrencies(PriceIndex index, string type, JsonElement coreItems, string primary,
        Dictionary<string, double> rates, HashSet<string> hasLine)
    {
        foreach (var item in coreItems.EnumerateArray())
        {
            var id = item.GetProperty("id").GetString()!;
            var name = item.GetProperty("name").GetString()!;
            var image = Str(item, "image") is { } path ? Absolute(path) : null;
            if (image != null)
                index.AddCurrencyIcon(id, image);
            if (hasLine.Contains(name) || index.HasExchange(name))
                continue;
            double? inPrimary = id == primary ? 1 : rates.TryGetValue(id, out var r) && r > 0 ? 1 / r : null;
            if (inPrimary is { } v)
            {
                hasLine.Add(name);
                index.Add(new PriceEntry(name, null, null, null, null, null, false, v * index.PrimaryToSmall, double.MaxValue, type, Icon: image));
            }
        }
    }

    // Rates are fixed from the first section that has them: sections are snapshotted at slightly different times,
    // and mixing them makes a Divine Orb cost "1.02 div".
    private static (string Primary, Dictionary<string, double> Rates) ReadCore(PriceIndex index, JsonElement root)
    {
        var game = index.Game;
        var rates = new Dictionary<string, double>(StringComparer.Ordinal);
        if (!root.TryGetProperty("core", out var core) || core.ValueKind != JsonValueKind.Object)
            return (game.SmallUnit, rates);
        var primary = Str(core, "primary") ?? game.SmallUnit;
        if (core.TryGetProperty("rates", out var r) && r.ValueKind == JsonValueKind.Object)
            foreach (var p in r.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Number)
                    rates[p.Name] = p.Value.GetDouble();

        if (index.RatesFixed)
            return (primary, rates);
        double? toSmall = primary == game.SmallUnit ? 1 : rates.TryGetValue(game.SmallUnit, out var s) && s > 0 ? s : null;
        if (toSmall is { } f)
        {
            double? divineInPrimary = primary == "divine" ? 1 : rates.TryGetValue("divine", out var d) && d > 0 ? 1 / d : null;
            index.FixRates(f, divineInPrimary * f);
        }
        return (primary, rates);
    }

    private static double? Trend(JsonElement line, string name)
    {
        if (!line.TryGetProperty(name, out var spark) || spark.ValueKind != JsonValueKind.Object || Num(spark, "totalChange") is not { } total)
            return null;
        var points = spark.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array
            ? data.EnumerateArray().Count(p => p.ValueKind == JsonValueKind.Number)
            : 0;
        return points >= 2 ? total : null;
    }

    private static string Absolute(string image) => image.StartsWith("http", StringComparison.Ordinal) ? image : ImageHost + image;

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static double? Num(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
}
