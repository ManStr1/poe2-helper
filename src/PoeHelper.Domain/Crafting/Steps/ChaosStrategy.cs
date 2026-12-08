namespace PoeHelper.Domain.Crafting;

// "One mod + Chaos": get to a rare with a single removable mod and reroll it with Chaos. Every orb replaces that mod
// from the whole pool, so the hit chance per orb is the target weight share; on average 1/p orbs.
internal sealed class ChaosStrategy(StepContext ctx)
{
    public IEnumerable<StepResult> Evaluate()
    {
        if (Preparation() is not { } preparation)
            yield break;
        var (prep, how, next) = preparation;
        var (rarePrefixes, rareSuffixes) = CraftAnalysis.Slots(ctx.Item with { Rarity = "Rare" });
        var lone = new SlotState(ctx.Mods.Where(m => m.Fractured).ToList(), rarePrefixes, rareSuffixes);
        var warning = ctx.Mods.Any(ctx.IsTarget) ? Phrase.Of(PhraseKey.StrategyRemovesTargets) : null;
        foreach (var (tier, min) in new[] { (0, 0), (1, 35), (2, 50) })
        {
            var chaos = CraftCurrencies.Tiered("Chaos Orb", tier);
            if (ctx.AddOne(lone, min, null) is not { Hit: > 0 } r)
                continue;
            List<(string, double)> plan = [.. prep, (chaos, 1 / r.Hit)];
            yield return new StepResult(Phrase.Of(PhraseKey.StrategyLabel, how, chaos), plan.Select(x => x.Item1).Distinct().ToList(),
                r.Hit, 0, StepGoal.ForChaos, null, ctx.Top(r.Dist), false, Spec: next, Warning: warning, Plan: plan);
        }
    }

    private (List<(string Currency, double Count)> Prep, Phrase How, StepSpec Next)? Preparation()
    {
        var removableCount = ctx.Mods.Count(m => !m.Fractured);
        return ctx.Item.Rarity switch
        {
            "Normal" => ([("Orb of Transmutation", 1), ("Regal Orb", 1), ("Orb of Annulment", 1)],
                Phrase.Of(PhraseKey.PrepareFromNormal), new StepSpec(StepAction.Add, Rarity: "Magic")),
            "Magic" => ([("Regal Orb", 1), .. removableCount > 0 ? [("Orb of Annulment", (double)removableCount)] : new List<(string, double)>()],
                removableCount > 0 ? Phrase.Of(PhraseKey.PrepareFromMagic) : "Regal", new StepSpec(StepAction.Add, Rarity: "Rare")),
            "Rare" when removableCount >= 2 => ([("Orb of Annulment", removableCount - 1)],
                Phrase.Of(PhraseKey.PrepareFromRare), new StepSpec(StepAction.Annul)),
            _ => null,
        };
    }
}
