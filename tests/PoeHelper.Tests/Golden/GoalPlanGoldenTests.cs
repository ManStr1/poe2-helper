using System.Text;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Golden;

public class GoalPlanGoldenTests
{
    private static readonly AmuletLab Lab = new(5);
    private static readonly CraftItem Rare = Lab.RareOfTwoExalts(i => i.Mods.Count == 4 && AmuletLab.Reached(i, ThreeTargets) == 0);
    private static readonly CraftItem LoneSpirit = MakeLone();

    private static CraftTarget ThreeTargets => AmuletLab.Target("to Spirit", "to maximum Life", "to Fire Resistance");

    private static CraftTarget SpellAndSpirit => AmuletLab.Target("to Level of all Spell Skills", "to Spirit");

    public static TheoryData<string> Scenarios => new() { "white", "rare", "white-spell-spirit", "lone-spirit", "white-life-value" };

    [Theory]
    [MemberData(nameof(Scenarios))]
    public Task Plan(string scenario)
    {
        var (item, target) = scenario switch
        {
            "white" => (Lab.White, ThreeTargets),
            "rare" => (Rare, ThreeTargets),
            "white-spell-spirit" => (Lab.White, SpellAndSpirit),
            "lone-spirit" => (LoneSpirit, SpellAndSpirit),
            "white-life-value" => (Lab.White, NextStepGoldenTests.TargetFor("life-min-value")),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };
        var analysis = AmuletLab.Analyze(item);
        var max = PlanTargets.MaxTargets(analysis, target);
        var text = new StringBuilder();
        text.AppendLine($"item {Describe.Item(item)}; max targets {max}");
        foreach (var fracture in new bool?[] { null, false, true })
        {
            text.AppendLine($"## fracture {fracture?.ToString() ?? "auto"}");
            text.Append(Describe.Plan(GoalPlan.Build(analysis, target, max, TestData.Price, fracture: fracture)));
        }
        return Verify(text.ToString()).UseParameters(scenario);
    }

    private static CraftItem MakeLone()
    {
        var magic = Lab.MagicWhere(i => AmuletLab.Has(i, "to Spirit"), mods: 1);
        var rare = Lab.Apply(magic, new StepSpec(StepAction.Add, Rarity: "Rare"));
        return rare with { Mods = rare.Mods.Where(m => m.Lines.Any(l => l.Contains("to Spirit", StringComparison.Ordinal))).ToList() };
    }
}
