namespace PoeHelper.Domain.Crafting;

// Reached: targets present in a fitting tier; ValuesMet: those of them whose rolled value also meets its threshold.
// Divine Orb never changes tiers but rerolls every value, so it succeeds only when all thresholds are met at once.
public readonly record struct TargetProgress(int Reached, int ValuesMet)
{
    public static TargetProgress Of(CraftAnalysis analysis, CraftTarget target)
    {
        var reached = NextStep.ReachedLadders(analysis, target);
        var mins = target.MinValue;
        var met = analysis.Mods.Count(i => i.Match is { } match && reached.Contains(match.LadderKey) &&
            (mins == null || !mins.TryGetValue(match.LadderKey, out var min) ||
             DivineOdds.FirstRoll(i.Mod.Lines) is { } roll && roll.Value >= min - 1e-9));
        return new TargetProgress(reached.Count, met);
    }

    public bool IsBetterThan(TargetProgress before) =>
        Reached > before.Reached || (Reached == before.Reached && ValuesMet > before.ValuesMet && ValuesMet == Reached);
}
