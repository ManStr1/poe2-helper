namespace PoeHelper.Domain.Crafting;

internal sealed class AddSteps(StepContext ctx, MissLoops loops, ExaltOutcomes exalts)
{
    public static readonly Phrase NoSlots = Phrase.Of(PhraseKey.NoFreeSlots);

    public StepResult Add(Phrase label, string[] currencies, int minLevel, AffixKind? only, Phrase? unavailable = null, string? rarity = null)
    {
        var item = ctx.Item;
        if (unavailable != null)
        {
            // A full rare can still be planned as "annul, then try" (GoalPlan).
            var full = unavailable == NoSlots && only == null && item.Rarity == "Rare" && ctx.Mods.Any(m => !m.Fractured)
                ? MissLoopsFor(currencies, minLevel, only, 0)
                : null;
            return new StepResult(label, currencies, 0, 0, StepGoal.Target, unavailable, [], false,
                Spec: full is { Count: > 0 } ? new StepSpec(StepAction.Add, minLevel, only, Rarity: rarity) : null, Loops: full);
        }
        if (ctx.AddOne(ctx.State, minLevel, only) is not { } r)
        {
            var why = only != null && !ctx.State.Free(only.Value)
                ? Phrase.Of(only == AffixKind.Prefix ? PhraseKey.NoFreePrefix : PhraseKey.NoFreeSuffix)
                : minLevel > 0 ? Phrase.Of(PhraseKey.NoModsOfLevel, minLevel, ctx.Ilvl) : Phrase.Of(PhraseKey.NoSuitableMods);
            return new StepResult(label, currencies, 0, 0, StepGoal.Target, why, [], false);
        }
        var missTakesSlot = item.Rarity == "Rare" || (item.Rarity == "Magic" && rarity == null);
        return new StepResult(label, currencies, r.Hit, 0, StepGoal.Target, null, ctx.Top(r.Dist), false,
            Spec: new StepSpec(StepAction.Add, minLevel, only, Rarity: rarity),
            Loops: missTakesSlot ? MissLoopsFor(currencies, minLevel, only, 1) : null);
    }

    public StepResult GreaterExaltation(string orb, int min)
    {
        var state = ctx.State;
        var label = $"{orb} + Greater Exaltation";
        string[] currencies = [orb, "Omen of Greater Exaltation"];
        var freeSlots = ctx.MaxPrefixes - state.Count(AffixKind.Prefix) + ctx.MaxSuffixes - state.Count(AffixKind.Suffix);
        if (freeSlots < 2)
            return new StepResult(label, currencies, 0, 0, StepGoal.Target, Phrase.Of(PhraseKey.NeedTwoFreeSlots), [], false);
        if (ctx.AddOne(state, min, null) is not { } first)
            return new StepResult(label, currencies, 0, 0, StepGoal.Target, Phrase.Of(PhraseKey.NoSuitableMods), [], false);
        var good = exalts.TwoModsHit(state, min);
        var outcomes = ctx.Memo($"two|{min}", s => exalts.TwoMods(s, min));
        return new StepResult(label, currencies, good, 0, StepGoal.Target, null, ctx.Top(first.Dist), false,
            Spec: new StepSpec(StepAction.Add, min, Count: 2),
            Loops: StepContext.Loops(loops.Annul(currencies, outcomes, loops.AnnulRisk(2)), loops.ByKind(currencies, outcomes, null)));
    }

    public StepResult Alchemy()
    {
        var (rarePrefixes, rareSuffixes) = CraftAnalysis.Slots(ctx.Item with { Rarity = "Rare" });
        var empty = new SlotState([], rarePrefixes, rareSuffixes);
        if (ctx.Candidates(empty, 0, null).Count == 0)
            return new StepResult("Orb of Alchemy", ["Orb of Alchemy"], 0, 0, StepGoal.Target, Phrase.Of(PhraseKey.NoSuitableMods), [], false);
        var good = 1 - exalts.Miss(empty, 4, []);
        return new StepResult("Orb of Alchemy", ["Orb of Alchemy"], good, 0, StepGoal.Target, null, [], false,
            Spec: new StepSpec(StepAction.Add, Count: 4, Rarity: "Rare"));
    }

    private IReadOnlyList<MissLoop> MissLoopsFor(string[] currencies, int minLevel, AffixKind? only, int added)
    {
        var outcomes = ctx.Memo($"one|{minLevel}|{only}", s => exalts.OneMod(s, minLevel, only));
        return StepContext.Loops(loops.Annul(currencies, outcomes, loops.AnnulRisk(added)), loops.ByKind(currencies, outcomes, only));
    }
}
