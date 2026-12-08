using System.Globalization;
using System.Text.RegularExpressions;
using PoeHelper.Domain.Crafting;

namespace PoeHelper.Domain.Farming;

public static class FarmMods
{
    public static TabletType? TabletOf(string text)
    {
        bool Has(params string[] words) => words.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));
        if (Has("Ritual", "Favours", "Tribute")) return TabletType.Ritual;
        if (Has("Delirium", "Simulacrum")) return TabletType.Delirium;
        if (Has("Breach", "Wombgift", "Hiveblood", "Vruun")) return TabletType.Breach;
        if (Has("Expedition", "Verisium", "Runic", "Logbook")) return TabletType.Expedition;
        if (Has("Vaal Beacon")) return TabletType.Temple;
        if (Has("Abyss")) return TabletType.Abyss;
        if (Has("Map Boss")) return TabletType.Overseer;
        return null;
    }

    public static TabletType? TabletOfBase(string baseType) =>
        Enum.GetValues<TabletType>().Cast<TabletType?>().FirstOrDefault(t => baseType.Contains(t + " Tablet", StringComparison.Ordinal));

    public static FarmRewardKind RewardKindOf(string template)
    {
        bool Has(string s) => template.Contains(s, StringComparison.OrdinalIgnoreCase);
        if (Has("Waystones found") || Has("map item drop chance")) return FarmRewardKind.WaystoneChance;
        if (Has("Rarity of Items") || Has("item drop rarity")) return FarmRewardKind.ItemRarity;
        if (Has("Pack size")) return FarmRewardKind.PackSize;
        if (Has("Magic and Rare Monsters")) return FarmRewardKind.MonsterRarity;
        if (Has("Rare Monsters") && !Has("chance of Monster Modifiers") || Has("number of rare packs")) return FarmRewardKind.RareMonsters;
        if (Has("number of magic packs")) return FarmRewardKind.MagicMonsters;
        if (Has("more Effectiveness")) return FarmRewardKind.Effectiveness;
        return FarmRewardKind.Other;
    }

    // Waystone properties in item text and their trade filters (map_filters, checked 2026-12-06: map_magic_monsters is
    // Monster Effectiveness, map_rare_monsters is Monster Rarity). Waystones have no Magic/Rare Monsters properties now.
    public static readonly IReadOnlyDictionary<FarmRewardKind, string> PropertyNames = new Dictionary<FarmRewardKind, string>
    {
        [FarmRewardKind.WaystoneChance] = "Waystone Drop Chance",
        [FarmRewardKind.ItemRarity] = "Item Rarity",
        [FarmRewardKind.PackSize] = "Pack Size",
        [FarmRewardKind.MonsterRarity] = "Monster Rarity",
        [FarmRewardKind.Effectiveness] = "Monster Effectiveness",
    };

    // "35(30-40)% Surpassing chance..." -> 35.
    public static double? FirstValue(IEnumerable<string> lines)
    {
        foreach (var line in lines)
            if (Regex.Match(line, @"-?\d+(?:\.\d+)?") is { Success: true } m)
                return double.Parse(m.Value, CultureInfo.InvariantCulture);
        return null;
    }

    public static IReadOnlyDictionary<FarmRewardKind, double> Properties(string itemText)
    {
        var result = new Dictionary<FarmRewardKind, double>();
        foreach (Match m in Regex.Matches(itemText, @"^(?<name>[A-Za-z ]+): (?<v>[+-]?\d+(?:\.\d+)?)%", RegexOptions.Multiline))
            foreach (var (kind, name) in PropertyNames)
                if (name == m.Groups["name"].Value)
                    result[kind] = Number(m.Groups["v"].Value);
        return result;
    }

    // poe2db "(5–9)", item "9(5-9)" or "24(24-20)" -> (min, max).
    public static IReadOnlyList<(double Min, double Max)> Ranges(IEnumerable<string> lines) =>
        lines.SelectMany(l => Regex.Matches(l, @"\((?<a>-?\d+(?:\.\d+)?)[–-](?<b>-?\d+(?:\.\d+)?)\)").Select(m =>
        {
            double a = Number(m.Groups["a"].Value), b = Number(m.Groups["b"].Value);
            return (Math.Min(a, b), Math.Max(a, b));
        })).ToList();

    // "9(5-9)" -> 9.
    public static IReadOnlyList<double> Rolls(IEnumerable<string> lines) =>
        lines.SelectMany(l => Regex.Matches(l, @"(?<v>-?\d+(?:\.\d+)?)\(-?\d").Select(m => Number(m.Groups["v"].Value))).ToList();

    public static string KeyOf(IEnumerable<string> lines) => string.Join(" / ", lines.Select(Template));

    // Numbers, ranges and rolls become "#" and signs are dropped ("+(20–24)%" and "-10(-10--8)%" -> "#%"),
    // so item lines and poe2db lines give the same template.
    public static string Template(string line)
    {
        var t = ModPages.Template(line.Replace('—', '–'));
        t = Regex.Replace(t, @"[+-]#", "#");
        return Regex.Replace(t, @"\s+", " ").Trim();
    }

    private static double Number(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
