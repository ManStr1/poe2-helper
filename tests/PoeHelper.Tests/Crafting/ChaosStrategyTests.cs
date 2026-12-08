using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

[Trait("Category", "Statistical")]
public class ChaosStrategyTests
{
    private const string StrategySuffix = "затем Chaos Orb до цели";

    private readonly AmuletLab _lab = new(11);
    private readonly CraftTarget _spirit = AmuletLab.Target("to Spirit");

    private CraftItem RareWithoutSpirit() =>
        _lab.RareOfTwoExalts(i => i.Mods.Count == 4 && !AmuletLab.Has(i, "to Spirit"));

    private StepResult? Strategy(CraftItem item) =>
        NextStep.Evaluate(AmuletLab.Analyze(item), _spirit).FirstOrDefault(r => r.Plan != null && r.Label.Text().EndsWith(StrategySuffix, StringComparison.Ordinal));

    private CraftItem AnnulToOneMod(CraftItem item)
    {
        while (item.Mods.Count > 1)
            item = _lab.Apply(item, new StepSpec(StepAction.Annul));
        return item;
    }

    [Fact]
    public void RareWithFourModsAnnulsThreeThenChaosOneOverChance()
    {
        var plan = Strategy(RareWithoutSpirit());

        Assert.NotNull(plan);
        Assert.Contains(plan.Plan!, x => x is { Currency: "Orb of Annulment", Count: 3 });
        Assert.Equal(StepAction.Annul, plan.Spec?.Action);
        Assert.True(plan.Good > 0);
        Assert.Equal(1 / plan.Good, plan.Plan!.First(x => x.Currency == "Chaos Orb").Count, 9);
    }

    [Fact]
    public void WithOneModPlainChaosEqualsStrategyAndStrategyDisappears()
    {
        var rare = RareWithoutSpirit();
        var strategyChance = Strategy(rare)!.Good;

        var steps = NextStep.Evaluate(AmuletLab.Analyze(AnnulToOneMod(rare)), _spirit);

        Assert.Equal(strategyChance, steps.First(r => r.Label == "Chaos Orb").Good, 12);
        Assert.All(steps, r => Assert.Null(r.Plan));
    }

    [Fact]
    public void SandboxChaosOnOneModHitsInAboutOneOverChanceOrbs()
    {
        var rare = RareWithoutSpirit();
        var expected = Strategy(rare)!.Plan!.First(x => x.Currency == "Chaos Orb").Count;
        var lone = AnnulToOneMod(rare);
        const int runs = 2000;
        long spent = 0;

        for (var k = 0; k < runs; k++)
        {
            var item = lone;
            do
            {
                item = _lab.Apply(item, new StepSpec(StepAction.Chaos));
                spent++;
            } while (!AmuletLab.Has(item, "to Spirit"));
        }

        Assert.InRange(spent / (double)runs / expected, 0.92, 1.08);
    }

    [Fact]
    public void MagicNeedsRegalAndTwoAnnulsWhiteNeedsTransmutationRegalAndAnnul()
    {
        var rareChance = Strategy(RareWithoutSpirit())!.Good;
        var magic = _lab.MagicWhere(i => !AmuletLab.Has(i, "to Spirit"), mods: 2);

        var magicPlan = Strategy(magic)!;
        var whitePlan = Strategy(_lab.White)!;

        Assert.Contains(magicPlan.Plan!, x => x is { Currency: "Regal Orb", Count: 1 });
        Assert.Contains(magicPlan.Plan!, x => x is { Currency: "Orb of Annulment", Count: 2 });
        Assert.Equal("Rare", magicPlan.Spec?.Rarity);
        Assert.Equal(rareChance, magicPlan.Good, 12);
        Assert.Equal(["Orb of Transmutation", "Regal Orb", "Orb of Annulment", "Chaos Orb"], whitePlan.Plan!.Select(x => x.Currency));
        Assert.Equal("Magic", whitePlan.Spec?.Rarity);
    }

    [Fact]
    public void TargetAlreadyOnItemWarns()
    {
        var item = AnnulToOneMod(RareWithoutSpirit());
        while (!AmuletLab.Has(item, "to Spirit") || item.Mods.Count < 2)
            item = _lab.Apply(item, new StepSpec(AmuletLab.Has(item, "to Spirit") ? StepAction.Add : StepAction.Chaos));

        Assert.Equal(Phrase.Of(PhraseKey.StrategyRemovesTargets), Strategy(item)?.Warning);
    }

    [Theory]
    [InlineData("Spirit", 0)]
    [InlineData("Spirit or Life", 0)]
    [InlineData("Life", 1)]
    public void AlchemyChanceMatchesSandbox(string goal, int topTiers)
    {
        var ladders = goal switch
        {
            "Spirit" => AmuletLab.Ladders("to Spirit"),
            "Life" => AmuletLab.Ladders("to maximum Life"),
            _ => AmuletLab.Ladders("to Spirit").Concat(AmuletLab.Ladders("to maximum Life")).ToHashSet(),
        };
        var target = new CraftTarget(ladders, topTiers);
        var alchemy = NextStep.Evaluate(AmuletLab.Analyze(_lab.White), target).First(r => r.Label == "Orb of Alchemy");
        const int sims = 20000;

        var hits = Enumerable.Range(0, sims).Count(_ =>
            AmuletLab.Analyze(_lab.Apply(_lab.White, alchemy.Spec!)) is { Mods.Count: 4 } a && NextStep.Reached(a, target) > 0);

        Assert.InRange(hits / (double)sims - alchemy.Good, -0.012, 0.012);
    }
}
