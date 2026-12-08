using System.Text.Json.Serialization;

namespace PoeHelper.Domain.Farming;

public enum FarmRuleMode { Want, Avoid }

// AtLeast works for trade only: stash search cannot count matches, so the regex treats it as Any.
public enum FarmWant { Any, All, AtLeast }

// Min: the first number of a wanted mod must be at least this (35 for "35% Surpassing chance"); null for any value.
public sealed record FarmRule(string ModKey, FarmRuleMode Mode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Min = null);

// A farming strategy of several parts (waystone and tablet variants). Each part has its own regex: stash search
// cannot express "waystones with A or tablets with B" in one line.
public sealed class FarmPreset
{
    public string Name { get; set; } = "";
    public List<FarmPart> Parts { get; set; } = [];
}

public sealed class FarmPart
{
    public FarmItemKind Item { get; set; } = FarmItemKind.Waystone;
    // null: any tablet.
    public TabletType? Tablet { get; set; }
    // Waystone tiers 1–16; 0 means no limit.
    public int TierMin { get; set; }
    public int TierMax { get; set; }
    public List<FarmRule> Rules { get; set; } = [];
    public FarmWant Want { get; set; } = FarmWant.Any;
    public int WantCount { get; set; } = 1;
    public Dictionary<FarmRewardKind, int> Thresholds { get; set; } = [];
    // Regex terms that could not be parsed on import; appended to the regex as is.
    public List<string> RawTerms { get; set; } = [];

    public IEnumerable<string> Keys(FarmRuleMode mode) => Rules.Where(r => r.Mode == mode).Select(r => r.ModKey);

    public int? MinOf(string key) =>
        Rules.FirstOrDefault(r => r.Mode == FarmRuleMode.Want && string.Equals(r.ModKey, key, StringComparison.OrdinalIgnoreCase))?.Min;

    public bool AnyTier => TierMin <= 1 && TierMax is 0 or 16;

    public Phrase Label => Item == FarmItemKind.Waystone
        ? AnyTier ? Phrase.Of(PhraseKey.Waystones) : Phrase.Of(PhraseKey.WaystonesOfTiers, Math.Max(1, TierMin), TierMax is > 0 ? TierMax : 16)
        : Tablet is { } t ? Phrase.Of(PhraseKey.Tablet, t.ToString()) : Phrase.Of(PhraseKey.AnyTablet);
}
