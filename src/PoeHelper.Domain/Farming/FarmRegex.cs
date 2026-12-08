using System.Text;

namespace PoeHelper.Domain.Farming;

// Stash regex for a farm preset. For "any of" the substrings are a greedy cover: one substring may cover several wanted
// mods ("extra" -> every "...as Extra Fire/Cold/...") but never an unwanted one. Random rare names and affix names in a
// magic item's name are not taken into account.
public sealed class FarmRegex
{
    public const int DefaultMaxLength = 250;

    private readonly FarmModPool _pool;
    private readonly FarmModIndex _index;

    public FarmRegex(FarmModPool pool)
    {
        _pool = pool;
        _index = new FarmModIndex(pool);
    }

    public static IReadOnlyList<string> FixedLines(FarmItemKind item)
    {
        var lines = new List<string> { "Rarity: Normal", "Rarity: Magic", "Rarity: Rare", "Item Level: 80", "Corrupted", "Unidentified" };
        if (item == FarmItemKind.Waystone)
        {
            lines.AddRange(["Item Class: Waystones",
                "Waystone (Tier 16)",
                "Revives Available: 5",
                "Can be used in a Map Device, allowing you to enter a Map. Waystones can only be used once."]);
            lines.AddRange(FarmMods.PropertyNames.Values.Select(n => $"{n}: +10% (augmented)"));
        }
        else
        {
            lines.AddRange(["Item Class: Tablet",
                "10 uses remaining",
                "Adds an Otherworldy Breach to a Map",
                "Adds a Kalguuran Expedition to a Map",
                "Adds a Mirror of Delirium to a Map",
                "Adds Ritual Altars to a Map",
                "Adds Irradiated to a Map",
                "Empowers the Map Boss of a Map",
                "Adds Abysses to a Map",
                "Adds Vaal Beacons to a Map"]);
            lines.AddRange(Enum.GetValues<TabletType>().Select(t => $"{t} Tablet"));
        }
        return lines;
    }

    public FarmRegexResult Build(FarmPart preset, int maxLength = DefaultMaxLength)
    {
        var warnings = new List<Phrase>();
        var terms = new List<FarmRegexTerm>();
        void Add(string text, FarmTermKind kind) => terms.Add(new FarmRegexTerm(text, kind));

        if (preset.Item == FarmItemKind.Waystone && (preset.TierMin > 1 || preset.TierMax is > 0 and < 16))
        {
            int min = Math.Max(1, preset.TierMin), max = preset.TierMax is > 0 and <= 16 ? preset.TierMax : 16;
            Add(StashSearch.Format($"tier {RegexNumbers.Grouped(RegexNumbers.NumberRange(min, max))}\\)"), FarmTermKind.Filter);
        }
        if (preset.Item == FarmItemKind.Tablet && preset.Tablet is { } tablet)
            Add(StashSearch.Format(_index.ShortestUnique($"{tablet} Tablet".ToLowerInvariant())), FarmTermKind.Filter);

        var want = _index.Mask(preset.Keys(FarmRuleMode.Want), warnings);
        var minTerms = new Dictionary<int, string>();
        foreach (var rule in preset.Rules.Where(r => r.Mode == FarmRuleMode.Want && r.Min is > 0))
            if (_index.GroupOf(rule.ModKey) is { } g)
            {
                if (_index.MinTerm(g, rule.Min!.Value) is { } term)
                {
                    minTerms[g] = term;
                    want &= ~(UInt128.One << g);
                }
                else
                    warnings.Add(Phrase.Of(PhraseKey.FarmMinNotExpressible, _index.Groups[g].Mods[0].Text, rule.Min));
            }
        if (want != 0 || minTerms.Count > 0)
        {
            if (preset.Want == FarmWant.All)
            {
                foreach (var g in FarmModIndex.Bits(want))
                    Add(StashSearch.Format(string.Join("|", _index.Cover(UInt128.One << g, warnings))), FarmTermKind.Want);
                foreach (var term in minTerms.OrderBy(t => t.Key).Select(t => t.Value))
                    Add(StashSearch.Format(term), FarmTermKind.Want);
            }
            else
            {
                if (preset.Want == FarmWant.AtLeast && preset.WantCount > 1)
                    warnings.Add(Phrase.Of(PhraseKey.FarmAtLeastNotExpressible, preset.WantCount));
                var alts = (want != 0 ? _index.Cover(want, warnings) : []).Concat(minTerms.OrderBy(t => t.Key).Select(t => t.Value));
                Add(StashSearch.Format(string.Join("|", alts)), FarmTermKind.Want);
            }
        }
        var avoid = _index.Mask(preset.Keys(FarmRuleMode.Avoid), warnings);
        if (avoid != 0)
            Add(StashSearch.Format(string.Join("|", _index.Cover(avoid, warnings)), negated: true), FarmTermKind.Avoid);

        foreach (var (kind, value) in preset.Thresholds.OrderBy(t => t.Key))
            if (value > 0 && PropertyTail(kind) is { } tail)
                Add(StashSearch.Format($"{tail} \\+{RegexNumbers.Grouped(RegexNumbers.AtLeast(value))}%"), FarmTermKind.Filter);

        foreach (var raw in preset.RawTerms)
            Add(raw, FarmTermKind.Raw);
        var text = string.Join(" ", terms.Select(t => t.Text));
        if (text.Length > maxLength)
            warnings.Add(Phrase.Of(PhraseKey.FarmTooLong, text.Length, maxLength));
        return new FarmRegexResult(text, warnings) { Terms = terms };
    }

    public FarmPart Import(string search, out List<Phrase> warnings) => new FarmRegexImport(_pool, _index).Import(search, out warnings);

    public static string Sample(string template) => template.Replace("#", "17");

    private static string? PropertyTail(FarmRewardKind kind)
    {
        if (!FarmMods.PropertyNames.TryGetValue(kind, out var name))
            return null;
        var full = (name + ":").ToLowerInvariant();
        var others = FarmMods.PropertyNames.Where(p => p.Key != kind).Select(p => (p.Value + ":").ToLowerInvariant())
            .Append("revives available:").Append("item level:").Append("rarity:").ToList();
        for (var len = 2; len <= full.Length; len++)
        {
            var tail = full[^len..];
            if (!tail.StartsWith(' ') && !others.Any(o => o.Contains(tail, StringComparison.Ordinal)))
                return tail;
        }
        return full;
    }

    public static string SampleItem(FarmItemKind item, IEnumerable<FarmMod> mods, int tier = 15,
        IReadOnlyDictionary<FarmRewardKind, int>? properties = null, TabletType tablet = TabletType.Breach)
    {
        var sb = new StringBuilder();
        if (item == FarmItemKind.Waystone)
        {
            sb.Append($"Item Class: Waystones\nRarity: Rare\nGrim Sigil\nWaystone (Tier {tier})\n--------\nRevives Available: 5\n");
            foreach (var (kind, value) in properties ?? new Dictionary<FarmRewardKind, int>())
                sb.Append($"{FarmMods.PropertyNames[kind]}: +{value}% (augmented)\n");
        }
        else
            sb.Append($"Item Class: Tablet\nRarity: Magic\n{tablet} Tablet\n--------\n10 uses remaining\n");
        sb.Append("--------\nItem Level: 80\n--------\n");
        foreach (var mod in mods)
            foreach (var t in mod.Templates)
                sb.Append(Sample(t)).Append('\n');
        if (item == FarmItemKind.Waystone)
            sb.Append("--------\nCan be used in a Map Device, allowing you to enter a Map. Waystones can only be used once.\n");
        return sb.ToString();
    }
}
