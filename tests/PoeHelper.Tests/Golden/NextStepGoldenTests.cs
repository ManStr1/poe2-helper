using System.Text;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Golden;

public class NextStepGoldenTests
{
    private static readonly AmuletLab Lab = new(5);
    private static readonly CraftItem Magic = Lab.MagicWhere(i => !AmuletLab.Has(i, "to Spirit"), mods: 2);
    private static readonly CraftItem Rare = Lab.RareOfTwoExalts(i => i.Mods.Count == 4 && !AmuletLab.Has(i, "to Spirit"));
    private static readonly CraftItem RareWithSpirit = Lab.RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Has(i, "to Spirit"));

    public static TheoryData<string> Targets => new() { "spirit", "spirit-life-fire", "life-t2", "spirit-normal-only", "spirit-lord-quality", "essence-enhancement", "life-min-value" };

    [Theory]
    [MemberData(nameof(Targets))]
    public Task AmuletSteps(string target)
    {
        var goal = TargetFor(target);
        var text = new StringBuilder();
        foreach (var (name, item) in new[] { ("white", Lab.White), ("magic", Magic), ("rare", Rare), ("rare with spirit", RareWithSpirit) })
        {
            var analysis = AmuletLab.Analyze(item);
            text.AppendLine($"## {name}: {Describe.Item(item)}");
            text.AppendLine($"reached {NextStep.Reached(analysis, goal)} max {PlanTargets.MaxTargets(analysis, goal)}");
            text.Append(Describe.Steps(NextStep.Evaluate(analysis, goal)));
        }
        return Verify(text.ToString()).UseParameters(target);
    }

    [Fact]
    public Task ChaosOnlyOnRareWithSpirit()
    {
        var goal = AmuletLab.Target("to Level of all Spell Skills", "to Spirit");
        return Verify(Describe.Steps(NextStep.Evaluate(AmuletLab.Analyze(RareWithSpirit), goal, chaosOnly: true)));
    }

    [Fact]
    public Task CorpusItemsSteps()
    {
        var text = new StringBuilder();
        var pages = TestData.ModPoolPages().ToHashSet();
        foreach (var (name, itemText) in TestData.Items("poe2"))
        {
            if (CraftItem.Parse(itemText) is not { } item || ModPages.For(item) is not { } page || !pages.Contains(page.Id))
                continue;
            var pool = TestData.ModPool(page.Id);
            var analysis = CraftAnalysis.Create(item, pool);
            var present = analysis.Mods.Where(m => m.Match != null).Select(m => m.Match!.LadderKey).ToHashSet();
            var goal = new CraftTarget(pool.Normal.Select(m => m.LadderKey).Where(k => !present.Contains(k)).Distinct().Order(StringComparer.Ordinal).Take(2).ToHashSet());
            text.AppendLine($"## {name}: {string.Join(", ", goal.Ladders)}");
            text.Append(Describe.Steps(NextStep.Evaluate(analysis, goal)));
        }
        return Verify(text.ToString());
    }

    internal static CraftTarget TargetFor(string name)
    {
        var pool = AmuletLab.Pool;
        var spirit = AmuletLab.Ladders("to Spirit");
        var life = AmuletLab.Ladders("to maximum Life");
        switch (name)
        {
            case "spirit":
                return new CraftTarget(spirit);
            case "spirit-life-fire":
                return AmuletLab.Target("to Spirit", "to maximum Life", "to Fire Resistance");
            case "life-t2":
                return new CraftTarget(life, MaxTier: life.ToDictionary(l => l, _ => 2));
            case "spirit-normal-only":
                return new CraftTarget(spirit, NormalOnly: spirit);
            case "spirit-lord-quality":
                var quality = pool.Desecrated.Where(m => m.Text.Contains("Quality of all Skills", StringComparison.Ordinal)).Select(m => m.LadderKey);
                return new CraftTarget(spirit.Concat(quality).ToHashSet());
            case "essence-enhancement":
                var enhancement = pool.Essence.First(m => m.Name == "Perfect Essence of Enhancement").LadderKey;
                return new CraftTarget(spirit.Append(enhancement).ToHashSet(), TopTiers: 1);
            case "life-min-value":
                var best = pool.Normal.Where(m => life.Contains(m.LadderKey)).MinBy(m => m.Tier)!;
                var min = DivineOdds.FirstRange(best.Text)!.Value.Hi - 4;
                return DivineOdds.WithMinValues(new CraftTarget(spirit.Concat(life).ToHashSet()), pool, new Dictionary<string, double> { [best.LadderKey] = min });
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, null);
        }
    }
}
