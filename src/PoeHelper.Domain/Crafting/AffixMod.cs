namespace PoeHelper.Domain.Crafting;

public enum AffixKind { Prefix, Suffix }

// Other: poe2db sections outside crafting (Breach, Liquid Emotions...), for reference only.
public enum AffixSource { Normal, Desecrated, Essence, Other }

// A poe2db mod of one item class. Tier 1 is the best, as in game; a ladder shares kind, families and text template.
// Weight is a community estimate, null when unknown (poe2db shows 1). Essence-only mods get LadderTag "crafted",
// so a lord mod with the same text and family (Amanamu's: Global Armour...) stays a separate target.
public sealed record AffixMod(
    string Name, int Level, AffixKind Kind, IReadOnlyList<string> Families, int? Weight, string Text, string Template,
    IReadOnlyList<string> Tags, AffixSource Source, string? LadderTag = null)
{
    public int Tier { get; internal set; } = 1;

    // Perfect and corrupted essences replace a random mod of a rare item; other essences turn a magic item rare.
    public bool PerfectEssence { get; init; }
    public int TierCount { get; internal set; } = 1;

    public string Category { get; init; } = "";

    // Computed once: it is read hundreds of times per sandbox step.
    public string LadderKey { get; } = $"{(LadderTag != null ? LadderTag + ":" : "")}{Kind}|{string.Join(",", Families)}|{Template}";

    public bool SharesFamily(IEnumerable<string> families) => Families.Any(families.Contains);
}

public sealed class ModPool
{
    public required string Page { get; init; }
    public required IReadOnlyList<AffixMod> Normal { get; init; }
    public required IReadOnlyList<AffixMod> Desecrated { get; init; }
    public required IReadOnlyList<AffixMod> Essence { get; init; }
    public IReadOnlyList<AffixMod> Others { get; init; } = [];
    // Non-empty poe2db sections with their mod counts, including non-affix ones (corruption, augments).
    public IReadOnlyList<(string Key, int Count)> Sections { get; init; } = [];
    public DateTime FetchedAt { get; init; }

    // With several matches, the one with the same tier wins.
    public AffixMod? Find(string name, AffixKind kind, int? tier)
    {
        foreach (var list in new[] { Normal, Essence, Desecrated })
        {
            var found = list.Where(m => m.Kind == kind && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (found.Count > 0)
                return found.FirstOrDefault(m => m.Tier == tier) ?? found[0];
        }
        return null;
    }

    public AffixMod? FindEssence(AffixKind kind, string template) =>
        Normal.FirstOrDefault(m => m.Kind == kind && m.Template == template) ??
        Essence.Where(m => m.Kind == kind && m.Template == template).OrderByDescending(m => m.Level).FirstOrDefault();

    public IReadOnlyList<AffixMod> Ladder(AffixMod mod) =>
        (mod.Source == AffixSource.Normal ? Normal : mod.Source == AffixSource.Essence ? Essence : Desecrated)
        .Where(m => m.LadderKey == mod.LadderKey).OrderBy(m => m.Tier).ToList();
}
