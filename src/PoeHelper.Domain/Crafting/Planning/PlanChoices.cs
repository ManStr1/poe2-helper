namespace PoeHelper.Domain.Crafting;

public static class PlanChoices
{
    // whiteBase: a missed single attempt (Transmutation, Alchemy) can start over on a new white base.
    public static PlanChoice? Choice(StepResult r, Func<string, double?> price, bool whiteBase = true)
    {
        var looped = r.Loops is { Count: > 0 };
        if ((r.Unavailable != null && !(r.Unavailable == NextStep.NoSlots && looped)) || (r.Good <= 0 && !looped) || r.Spec == null ||
            r.Risk > 1e-9 || (r.GoodLabel != StepGoal.Target && r.Plan == null))
            return null;
        // Whittling is safe only now: after new mods the lowest one may be a target.
        if (r.Repeatable && r.Spec.Remove == RemoveRule.Lowest)
            return null;
        if (r.Plan is { } plan)
            return r.Warning != null ? null : new PlanChoice(r, StagePolicy.Strategy, plan, Sum(plan, price));
        if (r.Loops is { } loops)
        {
            if (loops.Count == 0)
                return null;
            var best = loops.Select(l => (Loop: l, Cost: Sum(l.Expected, price))).OrderBy(x => x.Cost ?? double.MaxValue).First();
            var policy = best.Loop.How.Contains("Omen of Light", StringComparison.Ordinal) ? StagePolicy.LightLoop
                : best.Loop.How == NextStep.KindLoop ? StagePolicy.AnnulKindLoop : StagePolicy.AnnulLoop;
            return new PlanChoice(r, policy, best.Loop.Expected, best.Cost);
        }
        if (!r.Repeatable && !whiteBase && r.Good < 1 - 1e-9)
            return null;
        List<(string, double)> expected = r.Currencies.Select(c => (c, 1 / r.Good)).ToList();
        return new PlanChoice(r, r.Repeatable ? StagePolicy.Repeat : StagePolicy.Fresh, expected, Sum(expected, price));
    }

    public static double? Sum(IEnumerable<(string Currency, double Count)> items, Func<string, double?> price)
    {
        double sum = 0;
        foreach (var (currency, count) in items)
        {
            if (price(currency) is not { } p)
                return null;
            sum += p * count;
        }
        return sum;
    }

    public static double? Sum(Dictionary<string, double> used, Func<string, double?> price) =>
        Sum(used.Select(x => (x.Key, x.Value)), price);

    public static PlanChoice? Divine(CraftAnalysis current, CraftTarget target, Func<string, double?> price, bool evenIfMet = false)
    {
        if (DivineOdds.Odds(current, target) is not { Chance: > 0 } odds || (odds.Met && !evenIfMet) || price("Divine Orb") is not { } divine)
            return null;
        var step = new StepResult("Divine Orb", ["Divine Orb"], odds.Chance, 0, StepGoal.TargetValues, null, [], true,
            Spec: new StepSpec(StepAction.Divine));
        return new PlanChoice(step, StagePolicy.Divine, [("Divine Orb", 1 / odds.Chance)], divine / odds.Chance);
    }

    // risky: also consider Chaos that may strip a collected target (paying for its recovery); false for the recovery itself.
    public static PlanChoice? ForStage(CraftAnalysis current, CraftTarget target, IReadOnlySet<string> goalLadders, Func<string, double?> price,
        out CraftTarget stageTarget, bool risky = true)
    {
        stageTarget = target with { Ladders = NextStep.ReachedLadders(current, target).Concat(goalLadders).ToHashSet() };
        return All(current, stageTarget, price, current.Item.Rarity == "Normal", risky ? Recovery(current, target, price) : null)
            .Where(c => c.Cost != null).MinBy(c => c.Cost!.Value);
    }

    public static List<PlanChoice> All(CraftAnalysis current, CraftTarget stageTarget, Func<string, double?> price, bool white,
        PlanChoice? recovery)
    {
        var results = NextStep.Evaluate(current, stageTarget);
        var choices = results.Select(r => Choice(r, price, white)).OfType<PlanChoice>().ToList();
        if (recovery != null)
            choices.AddRange(RiskyChaos.Choices(current, stageTarget, results, price, recovery));
        return choices;
    }

    // Cost of bringing back a collected target that Chaos removed (the first non-fractured one is removed).
    public static PlanChoice? Recovery(CraftAnalysis current, CraftTarget target, Func<string, double?> price)
    {
        if (current.Item.Rarity != "Rare")
            return null;
        var kept = NextStep.ReachedLadders(current, target);
        var index = current.Mods.Select((m, i) => (m, i))
            .FirstOrDefault(x => x.m.Mod.Origin != ModOrigin.Fractured && x.m.Match != null && kept.Contains(x.m.Match.LadderKey));
        if (index.m == null)
            return null;
        var item = current.Item with { Mods = current.Item.Mods.Where((_, i) => i != index.i).ToList() };
        var without = CraftAnalysis.Create(item, current.Pool);
        return ForStage(without, target, new HashSet<string> { index.m.Match!.LadderKey }, price, out _, risky: false);
    }
}
