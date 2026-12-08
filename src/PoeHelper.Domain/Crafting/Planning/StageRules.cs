namespace PoeHelper.Domain.Crafting;

internal static class StageRules
{
    // Same rule as the annul chain model: the kind with the smaller target share among removable mods.
    public static AffixKind ForcedKind(CraftAnalysis a, CraftTarget target)
    {
        var kept = NextStep.ReachedLadders(a, target);
        double Share(AffixKind kind)
        {
            var ofKind = a.Mods.Where(m => m.Mod.Kind == kind && m.Mod.Origin != ModOrigin.Fractured).ToList();
            return ofKind.Count == 0 ? double.MaxValue : ofKind.Count(m => m.Match != null && kept.Contains(m.Match.LadderKey)) / (double)ofKind.Count;
        }
        return Share(AffixKind.Suffix) < Share(AffixKind.Prefix) ? AffixKind.Suffix : AffixKind.Prefix;
    }

    public static int MinLevel(string orb) =>
        orb.StartsWith("Perfect ", StringComparison.Ordinal) ? 50 : orb.StartsWith("Greater ", StringComparison.Ordinal) ? 35 : 0;
}
