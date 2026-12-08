using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

[Trait("Category", "Statistical")]
public class DesecrateStepTests
{
    private readonly AmuletLab _lab = new(7);
    private readonly HashSet<string> _spirit = AmuletLab.Ladders("to Spirit");
    private readonly HashSet<string> _quality = AmuletLab.Pool.Desecrated.Where(m => m.Text.Contains("Quality of all Skills")).Select(m => m.LadderKey).ToHashSet();
    private readonly CraftAnalysis _item;

    public DesecrateStepTests()
    {
        while (true)
        {
            var rare = _lab.Apply(_lab.Magic(), new StepSpec(StepAction.Add, Rarity: "Rare"));
            var analysis = AmuletLab.Analyze(rare);
            if (analysis is { Prefixes: 1, Suffixes: 1 } && !AmuletLab.Has(rare, "Spirit"))
            {
                _item = analysis;
                return;
            }
        }
    }

    private StepResult Row(CraftTarget target, string label) => NextStep.Evaluate(_item, target).First(r => r.Label == label);

    [Fact]
    public void PlainBoneOffersSpiritWithoutWarning()
    {
        var bone = Row(new CraftTarget(_spirit), "Preserved Collarbone");

        Assert.True(bone.Good > 0);
        Assert.Null(bone.Warning);
    }

    [Fact]
    public void NormalOnlyTargetIsNotCountedFromDesecrate()
    {
        var normalOnly = new CraftTarget(_spirit, NormalOnly: _spirit);

        Assert.Equal(0, Row(normalOnly, "Preserved Collarbone").Good);
        Assert.NotNull(Row(normalOnly, "Preserved Collarbone").Warning);
        Assert.Equal(Row(new CraftTarget(_spirit), "Exalted Orb").Good, Row(normalOnly, "Exalted Orb").Good, 12);
        for (var k = 0; k < 2000; k++)
        {
            var sim = CraftSim.Apply(_item, new StepSpec(StepAction.Desecrate), _lab.Rng);
            if (sim.RevealOptions?.FirstOrDefault(o => _spirit.Contains(o.LadderKey)) is not { } pick)
                continue;
            var revealed = AmuletLab.Analyze(CraftSim.Reveal(sim.Item, sim.RevealIndex!.Value, pick, _lab.Rng));
            Assert.Equal(1, NextStep.Reached(revealed, new CraftTarget(_spirit)));
            Assert.Equal(0, NextStep.Reached(revealed, normalOnly));
            return;
        }
        Assert.Fail("Spirit was never revealed");
    }

    [Fact]
    public void LordTargetNeedsLordOmenAndMatchesSandbox()
    {
        var both = new CraftTarget(_spirit.Concat(_quality).ToHashSet());
        var plain = Row(both, "Preserved Collarbone");
        var lord = Row(both, "Preserved Collarbone + Omen of the Blackblooded");

        Assert.Equal(0, plain.Good);
        Assert.NotNull(plain.Warning);
        Assert.Null(lord.Unavailable);
        Assert.True(lord.Good > 0);
        Assert.Equal("Kurgal", lord.Spec?.Lord);
        const int runs = 4000;
        var seen = Enumerable.Range(0, runs).Count(_ => CraftSim.Apply(_item, lord.Spec!, _lab.Rng).RevealOptions?.Any(o => _quality.Contains(o.LadderKey)) == true);
        Assert.InRange(seen / (double)runs - lord.Good, -0.05, 0.05);
    }

    [Fact]
    public void AfterRevealingLordModBonesAreUnavailable()
    {
        var both = new CraftTarget(_spirit.Concat(_quality).ToHashSet());
        var spec = Row(both, "Preserved Collarbone + Omen of the Blackblooded").Spec!;
        for (var k = 0; k < 1000; k++)
        {
            var sim = CraftSim.Apply(_item, spec, _lab.Rng);
            if (sim.RevealOptions?.FirstOrDefault(o => _quality.Contains(o.LadderKey)) is not { } pick)
                continue;
            var after = AmuletLab.Analyze(CraftSim.Reveal(sim.Item, sim.RevealIndex!.Value, pick, _lab.Rng));
            var bones = NextStep.Evaluate(after, both).Where(r => r.Label.Text().Contains("Collarbone")).ToList();
            Assert.Equal(1, NextStep.Reached(after, both));
            Assert.NotEmpty(bones);
            Assert.All(bones, r => Assert.NotNull(r.Unavailable));
            Assert.Same(after.Item, CraftSim.Apply(after, new StepSpec(StepAction.Desecrate), _lab.Rng).Item);
            return;
        }
        Assert.Fail("Lord mod was never revealed");
    }

    [Fact]
    public void CraftedEssenceTargetIsNotOfferedFromBones()
    {
        var enhancement = AmuletLab.Pool.Essence.First(m => m.Name == "Perfect Essence of Enhancement");
        var rare = _lab.RareOfTwoExalts(i => i.Mods.Count == 4);

        var bones = NextStep.Evaluate(AmuletLab.Analyze(rare), new CraftTarget(new HashSet<string> { enhancement.LadderKey }))
            .Where(r => r.Spec?.Action == StepAction.Desecrate && r.Good > 0);

        Assert.Empty(bones);
    }
}
