namespace PoeHelper.Domain.Crafting;

internal static class ModCandidates
{
    public static List<AffixMod> Normal(ModPool pool, int ilvl, IReadOnlySet<string> taken, Func<AffixKind, bool> free,
        int minLevel, AffixKind? only) =>
        pool.Normal.Where(m => m.Weight != null && m.Level <= ilvl && m.Level >= minLevel && (only == null || m.Kind == only)
                               && free(m.Kind) && !m.SharesFamily(taken)).ToList();

    public static List<AffixMod> Lord(ModPool pool, int ilvl, IReadOnlySet<string> taken, Func<AffixKind, bool> free,
        int minLevel, string lord) =>
        pool.Desecrated.Where(m => AffixSources.Lord(m) == lord && m.Level <= ilvl && m.Level >= minLevel && free(m.Kind)
                                   && !m.SharesFamily(taken)).ToList();
}
