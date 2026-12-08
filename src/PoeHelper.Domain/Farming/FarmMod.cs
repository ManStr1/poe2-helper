using PoeHelper.Domain.Crafting;

namespace PoeHelper.Domain.Farming;

public enum FarmItemKind { Waystone, Tablet }

public enum TabletType { Breach, Expedition, Delirium, Ritual, Irradiated, Overseer, Abyss, Temple }

// Waystone properties that mod rewards add up to (the lines above "Item Level").
public enum FarmRewardKind { WaystoneChance, ItemRarity, PackSize, MonsterRarity, MagicMonsters, RareMonsters, Effectiveness, Other }

// Waystone mod rewards are not shown as mod lines but add up to the waystone properties (Pack Size, Item Rarity...).
// Template is the poe2db line template or a hidden stat name.
public sealed record FarmReward(string Template, double Value)
{
    public FarmRewardKind Kind => FarmMods.RewardKindOf(Template);
}

public sealed record FarmModTier(IReadOnlyList<string> Lines, IReadOnlyList<FarmReward> Rewards);

// Key is the template of the visible lines without numbers: it finds the mod in item text and survives patch range changes.
// Tablet is null for mods shared by all tablets.
public sealed record FarmMod(
    FarmItemKind Item, AffixKind Kind, bool Desecrated, string? Name, TabletType? Tablet,
    string Key, IReadOnlyList<string> Templates, IReadOnlyList<FarmModTier> Tiers)
{
    // Lines of the best (last) tier.
    public string Text => string.Join(" / ", Tiers[^1].Lines);

    // Rewards of the detected tier, otherwise those all tiers share (mods without numbers differ only in hidden stats).
    public IReadOnlyList<FarmReward>? RewardsFor(IReadOnlyList<string> itemLines)
    {
        if (TierFor(itemLines) is { } tier)
            return tier.Rewards;
        static string Visible(FarmModTier t) =>
            string.Join("|", t.Rewards.Where(r => r.Kind != FarmRewardKind.Other).Select(r => $"{r.Kind}:{r.Value}"));
        return Tiers.Select(Visible).Distinct().Count() == 1 ? Tiers[0].Rewards : null;
    }

    // By ranges like "9(5-9)" first, then by value; a single tier is the answer.
    public FarmModTier? TierFor(IReadOnlyList<string> itemLines)
    {
        if (Tiers.Count == 1)
            return Tiers[0];
        var ranges = FarmMods.Ranges(itemLines);
        if (ranges.Count > 0 && Tiers.FirstOrDefault(t => FarmMods.Ranges(t.Lines).SequenceEqual(ranges)) is { } exact)
            return exact;
        var values = FarmMods.Rolls(itemLines);
        return Tiers.FirstOrDefault(t =>
        {
            var tierRanges = FarmMods.Ranges(t.Lines);
            return tierRanges.Count == values.Count && tierRanges.Count > 0 &&
                   tierRanges.Zip(values).All(p => p.Second >= p.First.Min && p.Second <= p.First.Max);
        });
    }
}

public sealed class FarmModPool
{
    public required FarmItemKind Item { get; init; }
    public required IReadOnlyList<FarmMod> Mods { get; init; }
    public DateTime FetchedAt { get; init; }

    // kind: tablets have the same text both as a prefix and as a suffix.
    public FarmMod? Find(IEnumerable<string> lines, AffixKind? kind = null)
    {
        var key = FarmMods.KeyOf(lines);
        var candidates = Mods.Where(m => m.Key == key).ToList();
        if (candidates.Count == 0)
        {
            // A multi-line mod may come partially: search by its first line.
            var first = key.Split(" / ")[0];
            candidates = Mods.Where(m => m.Templates.Count > 0 && m.Templates[0] == first).ToList();
        }
        return candidates.FirstOrDefault(m => m.Kind == kind) ?? candidates.FirstOrDefault();
    }
}
