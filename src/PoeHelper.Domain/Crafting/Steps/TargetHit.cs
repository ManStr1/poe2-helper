namespace PoeHelper.Domain.Crafting;

public sealed class TargetHit(ModPool pool, int ilvl, CraftTarget target)
{
    private readonly Dictionary<string, int> _best = pool.Normal.Concat(pool.Desecrated).Where(m => m.Level <= ilvl).GroupBy(m => m.LadderKey)
        .ToDictionary(g => g.Key, g => g.Min(m => m.Tier));

    public int BestTier(string ladder) => _best.GetValueOrDefault(ladder, 1);

    // Essence-only mods have no tier ladder: the essence grade is picked when buying it.
    public bool Matches(AffixMod m) => target.Ladders.Contains(m.LadderKey) &&
                                       (m.Source == AffixSource.Essence || target.TierOk(m.LadderKey, m.Tier, BestTier(m.LadderKey)));
}
