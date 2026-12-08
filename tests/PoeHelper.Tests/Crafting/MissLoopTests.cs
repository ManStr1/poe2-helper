using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

[Trait("Category", "Statistical")]
public class MissLoopTests
{
    private readonly AmuletLab _lab = new(11);
    private readonly CraftItem _rare;
    private readonly CraftTarget _spiritAndKept;

    public MissLoopTests()
    {
        _rare = _lab.RareOfTwoExalts(i => i.Mods.Count == 4 && !AmuletLab.Has(i, "to Spirit"));
        var kept = AmuletLab.Analyze(_rare).Mods.First(m => m.Match != null).Match!.LadderKey;
        _spiritAndKept = new CraftTarget(AmuletLab.Ladders("to Spirit").Append(kept).ToHashSet());
    }

    [Theory]
    [InlineData("Exalted Orb", "Exalted Orb", 3000, false)]
    [InlineData("Exalted Orb + Greater Exaltation", "Exalted Orb", 1500, false)]
    [InlineData("Preserved Collarbone", "Preserved Collarbone", 3000, true)]
    public void AnnulmentLoopModelMatchesSandbox(string label, string orb, int loops, bool spiritOnly)
    {
        var goal = spiritOnly ? AmuletLab.Target("to Spirit") : _spiritAndKept;
        var row = NextStep.Evaluate(AmuletLab.Analyze(_rare), goal).First(r => r.Label == label);
        var expected = row.Loops!.First(l => l.How == "Orb of Annulment").Expected.ToDictionary(x => x.Currency, x => x.Count);

        var (tries, annuls) = SimulateLoops(row, goal, loops);

        Assert.InRange(tries / expected[orb], 0.8, 1.08);
        Assert.InRange(annuls / expected["Orb of Annulment"], 0.8, 1.08);
    }

    [Theory]
    [InlineData("Exalted Orb")]
    [InlineData("Exalted Orb + Greater Exaltation")]
    public void KindAnnulmentLoopModelMatchesSandbox(string label)
    {
        var rare = new AmuletLab(5).RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Reached(i, AmuletLab.Target("to Spirit", "to maximum Life", "to Fire Resistance")) == 0);
        var kept = AmuletLab.Analyze(rare).Mods.First(m => m.Match != null).Match!.LadderKey;
        var target = new CraftTarget(AmuletLab.Ladders("to Spirit").Append(kept).ToHashSet());
        var row = NextStep.Evaluate(AmuletLab.Analyze(rare), target).First(r => r.Label == label);
        var loop = row.Loops!.First(l => l.How == NextStep.KindLoop);
        var choice = new PlanChoice(row, StagePolicy.AnnulKindLoop, loop.Expected, null);
        const int sims = 1500;
        var used = new Dictionary<string, double>();

        for (var k = 0; k < sims; k++)
        {
            var run = StageRunner.Run(AmuletLab.Analyze(rare), choice, target, _lab.Rng);
            Assert.NotNull(run);
            foreach (var (currency, count) in run!.Used)
                used[currency] = used.GetValueOrDefault(currency) + count;
        }

        foreach (var (currency, model) in loop.Expected.Where(x => x.Count >= 0.5))
            Assert.InRange(used.GetValueOrDefault(currency) / sims / model, 0.8, 1.2);
    }

    private (double Tries, double Annuls) SimulateLoops(StepResult row, CraftTarget goal, int loops)
    {
        var startReached = AmuletLab.Reached(_rare, goal);
        var bone = row.Spec!.Action == StepAction.Desecrate;
        long tries = 0, annuls = 0;
        for (var k = 0; k < loops; k++)
        {
            var item = _rare;
            var reached = startReached;
            for (var step = 0; step <= 100_000; step++)
            {
                var blocked = bone && item.Mods.Any(m => m.Origin == ModOrigin.Desecrated);
                var (added, junk) = blocked ? (item, 0) : Added(item, row, goal);
                if (junk <= 0)
                {
                    item = _lab.Apply(item, new StepSpec(StepAction.Annul));
                    annuls++;
                    reached = AmuletLab.Reached(item, goal);
                    continue;
                }
                tries++;
                item = added;
                var now = AmuletLab.Reached(item, goal);
                if (now > startReached)
                    break;
                for (var j = 0; !bone && j < junk - (now - reached); j++, annuls++)
                    item = _lab.Apply(item, new StepSpec(StepAction.Annul));
                reached = AmuletLab.Reached(item, goal);
            }
        }
        return (tries / (double)loops, annuls / (double)loops);
    }

    private (CraftItem Item, int Junk) Added(CraftItem item, StepResult row, CraftTarget goal)
    {
        var result = CraftSim.Apply(AmuletLab.Analyze(item), row.Spec!, _lab.Rng);
        var added = result.Item;
        if (result is { RevealIndex: { } index, RevealOptions: { } options })
            added = CraftSim.Reveal(result.Item, index, options.FirstOrDefault(o => goal.Ladders.Contains(o.LadderKey)) ?? options[0], _lab.Rng);
        return (added, added.Mods.Count - item.Mods.Count);
    }
}
