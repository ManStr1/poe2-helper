namespace PoeHelper.Domain.Crafting;

internal sealed class EssenceSteps(StepContext ctx)
{
    private readonly List<AffixMod> _hits = ctx.Pool.Essence
        .Where(e => e.Name.Contains("Essence", StringComparison.Ordinal) && ctx.Hit(ctx.AsNormal(e)))
        .OrderBy(e => e.Level).ToList();

    public IEnumerable<StepResult> ForMagic() => _hits.Where(e => !e.PerfectEssence).Select(Magic);

    public IEnumerable<StepResult> ForRare()
    {
        var removable = ctx.Removable;
        var prefixes = removable.Where(m => m.Kind == AffixKind.Prefix).ToList();
        var suffixes = removable.Where(m => m.Kind == AffixKind.Suffix).ToList();
        foreach (var essence in _hits.Where(e => e.PerfectEssence))
        {
            yield return Perfect(essence, essence.Name, [essence.Name], removable, RemoveRule.Any);
            yield return Perfect(essence, $"{essence.Name} + Sinistral Crystallisation", [essence.Name, "Omen of Sinistral Crystallisation"],
                prefixes, RemoveRule.Prefix);
            yield return Perfect(essence, $"{essence.Name} + Dextral Crystallisation", [essence.Name, "Omen of Dextral Crystallisation"],
                suffixes, RemoveRule.Suffix);
        }
    }

    private StepResult Magic(AffixMod essence)
    {
        List<(string, double)> outcome = [(ctx.AsNormal(essence).Text, 1)];
        if (essence.SharesFamily(ctx.State.Families))
            return new StepResult(essence.Name, [essence.Name], 0, 0, StepGoal.Target, Phrase.Of(PhraseKey.EssenceFamilyTaken), outcome, false);
        return new StepResult(essence.Name, [essence.Name], 1, 0, StepGoal.Target, null, outcome, false,
            Spec: new StepSpec(StepAction.Essence, Rarity: "Rare", Essence: essence));
    }

    private StepResult Perfect(AffixMod essence, Phrase label, string[] currencies, List<PresentMod> removable, RemoveRule rule)
    {
        List<(string, double)> outcome = [(ctx.AsNormal(essence).Text, 1)];
        var valid = removable.Where(r => ctx.State.Without(r) is var s && s.Free(essence.Kind) && !essence.SharesFamily(s.Families)).ToList();
        if (valid.Count == 0)
            return new StepResult(label, currencies, 0, 0, StepGoal.Target,
                Phrase.Of(removable.Count == 0 ? PhraseKey.NothingToRemove : PhraseKey.EssenceWontFit), outcome, false);
        var risk = valid.Count(ctx.IsTarget) / (double)valid.Count;
        return new StepResult(label, currencies, 1 - risk, risk, StepGoal.Target, null, outcome, false,
            Spec: new StepSpec(StepAction.Essence, Remove: rule, Essence: essence));
    }
}
