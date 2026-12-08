using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

[Trait("Category", "Statistical")]
public class TargetRulesTests
{
    private readonly AmuletLab _lab = new(5);
    private readonly string _life = AmuletLab.Ladders("to maximum Life").Single();

    private CraftItem RareWithoutTargets() =>
        _lab.RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Reached(i, AmuletLab.Target("to Spirit", "to maximum Life", "to Fire Resistance")) == 0);

    private CraftTarget AnyLife => new(new HashSet<string> { _life });

    private CraftTarget LifeT2 => AnyLife with { MaxTier = new Dictionary<string, int> { [_life] = 2 } };

    [Fact]
    public void TierThresholdNarrowsChaosHitAndMatchesSandbox()
    {
        var rare = RareWithoutTargets();
        var any = NextStep.Evaluate(AmuletLab.Analyze(rare), AnyLife).First(r => r.Label == "Chaos Orb");
        var t2 = NextStep.Evaluate(AmuletLab.Analyze(rare), LifeT2).First(r => r.Label == "Chaos Orb");
        const int tries = 20000;

        var hits = Enumerable.Range(0, tries).Count(_ => AmuletLab.Reached(_lab.Apply(rare, t2.Spec!), LifeT2) > 0);

        Assert.InRange(t2.Good, double.Epsilon, any.Good - double.Epsilon);
        Assert.InRange(hits / (double)tries / t2.Good, 0.8, 1.2);
    }

    [Fact]
    public void ModBelowTierThresholdIsJunk()
    {
        var low = AmuletLab.Pool.Normal.First(m => m.LadderKey == _life && m.Tier == 5);
        var item = _lab.Apply(RareWithoutTargets(), new StepSpec(StepAction.Annul));
        item = item with { Mods = [.. item.Mods, new CraftMod(low.Kind, ModOrigin.Normal, low.Name, low.Tier, [], [low.Text])] };
        var analysis = AmuletLab.Analyze(item);

        Assert.Equal(1, NextStep.Reached(analysis, AnyLife));
        Assert.Equal(0, NextStep.Reached(analysis, LifeT2));
        Assert.Equal(0, NextStep.Evaluate(analysis, LifeT2).First(r => r.Label == "Orb of Annulment").Risk);
    }

    [Fact]
    public void ChaosOnLoneTargetModIsUnavailable()
    {
        var target = AmuletLab.Target("to Spirit", "to maximum Life");
        var item = _lab.RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Reached(i, target) == 1);
        while (item.Mods.Count > 1)
        {
            var junk = AmuletLab.Analyze(item).Mods.Select((m, i) => (m, i)).First(x => x.m.Match == null || !target.Ladders.Contains(x.m.Match.LadderKey)).i;
            item = item with { Mods = item.Mods.Where((_, i) => i != junk).ToList() };
        }

        var chaos = NextStep.Evaluate(AmuletLab.Analyze(item), target).First(r => r.Label == "Chaos Orb");

        Assert.Equal(0, chaos.Good);
        Assert.NotNull(chaos.Unavailable);
    }

    [Fact]
    public void ChaosHitCountsOnlyGainedTargets()
    {
        var target = AmuletLab.Target("to Spirit", "to maximum Life");
        var item = _lab.RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Reached(i, target) == 1);
        var chaos = NextStep.Evaluate(AmuletLab.Analyze(item), target).First(r => r.Label == "Chaos Orb");
        const int tries = 20000;

        var gained = Enumerable.Range(0, tries).Count(_ => AmuletLab.Reached(_lab.Apply(item, chaos.Spec!), target) > 1);

        Assert.InRange(gained / (double)tries / chaos.Good, 0.8, 1.2);
    }

    // A T1 Life mod rolled at its minimum, with a threshold 4 below the maximum.
    private (CraftItem Item, CraftTarget Target, AffixMod T1, (double Lo, double Hi, int Digits) Range) LifeBelowThreshold()
    {
        var lifeLadder = AmuletLab.Ladders("to maximum Life");
        var t1 = AmuletLab.Pool.Normal.Where(m => lifeLadder.Contains(m.LadderKey)).MinBy(m => m.Tier)!;
        var range = DivineOdds.FirstRange(t1.Text)!.Value;
        var target = DivineOdds.WithMinValues(new CraftTarget(lifeLadder), AmuletLab.Pool, new Dictionary<string, double> { [t1.LadderKey] = range.Hi - 4 });
        var rare = RareWithoutTargets();
        var item = rare with { Mods = [.. rare.Mods.Take(3), CraftSim.Rolled(t1, ModOrigin.Normal, _lab.Rng) with { Lines = [$"+{range.Lo}({range.Lo}-{range.Hi}) to maximum Life"] }] };
        return (item, target, t1, range);
    }

    [Fact]
    public void DivineChanceMatchesValueRangeAndSandbox()
    {
        var (item, target, t1, range) = LifeBelowThreshold();
        var analysis = AmuletLab.Analyze(item);

        var divine = NextStep.Evaluate(analysis, target).First(r => r.Label == "Divine Orb");
        const int tries = 4000;
        var hits = Enumerable.Range(0, tries).Count(_ => DivineOdds.Odds(AmuletLab.Analyze(_lab.Apply(item, new StepSpec(StepAction.Divine))), target) is { Met: true });

        Assert.Equal(1, target.ValueTier![t1.LadderKey]);
        Assert.Null(divine.Unavailable);
        Assert.Equal(5 / (range.Hi - range.Lo + 1), divine.Good, 9);
        Assert.InRange(hits / (double)tries - divine.Good, -0.03, 0.03);
    }

    [Fact]
    public void DivineRepeatStopsWhenValueThresholdIsMet()
    {
        var (item, target, _, _) = LifeBelowThreshold();
        var divine = NextStep.Evaluate(AmuletLab.Analyze(item), target).First(r => r.Label == "Divine Orb");
        var start = TargetProgress.Of(AmuletLab.Analyze(item), target);

        var attempts = new List<int>();
        for (var run = 0; run < 300; run++)
        {
            var (current, n) = (item, 0);
            do
            {
                current = _lab.Apply(current, new StepSpec(StepAction.Divine));
                n++;
            }
            while (!TargetProgress.Of(AmuletLab.Analyze(current), target).IsBetterThan(start) && n < 1000);
            Assert.True(DivineOdds.Odds(AmuletLab.Analyze(current), target) is { Met: true });
            attempts.Add(n);
        }

        Assert.Equal(new TargetProgress(1, 0), start);
        Assert.InRange(attempts.Average() * divine.Good, 0.8, 1.2);
    }

    [Fact]
    public void TierBelowValueThresholdIsNotTarget()
    {
        var lifeLadder = AmuletLab.Ladders("to maximum Life");
        var t1 = AmuletLab.Pool.Normal.Where(m => lifeLadder.Contains(m.LadderKey)).MinBy(m => m.Tier)!;
        var target = DivineOdds.WithMinValues(new CraftTarget(lifeLadder), AmuletLab.Pool,
            new Dictionary<string, double> { [t1.LadderKey] = DivineOdds.FirstRange(t1.Text)!.Value.Hi - 4 });
        var t3 = AmuletLab.Pool.Normal.Where(m => lifeLadder.Contains(m.LadderKey)).First(m => m.Tier == 3);
        var rare = RareWithoutTargets();

        var item = rare with { Mods = [.. rare.Mods.Take(3), CraftSim.Rolled(t3, ModOrigin.Normal, _lab.Rng)] };

        Assert.Equal(0, AmuletLab.Reached(item, target));
    }
}
