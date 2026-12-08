
namespace PoeHelper.Tests.Support;

public sealed class PlanWalker(GoalPlanResult plan, CraftItem start, CraftTarget target, int goal, Random rng)
{
    private const int MaxRestarts = 50;

    public int Failed { get; private set; }

    public double Walk()
    {
        var item = start;
        double cost = 0, passStart = 0;
        var restarts = 0;
        for (var i = 0; i < plan.Stages.Count; i++)
        {
            var stage = plan.Stages[i];
            var current = AmuletLab.Analyze(item);
            switch (stage.Choice.Policy)
            {
                case StagePolicy.Fracture:
                    if (FracturePlan.Choice(current, target, goal, TestData.Price, cost - passStart, start.Rarity == "Normal") is not { } fracture ||
                        StageRunner.Run(current, fracture, target, rng) is not { } fractured)
                        continue;
                    cost += Spent(fractured.Used);
                    if (!IsFracturedTarget(fractured.Item) && start.Rarity == "Normal" && ++restarts < MaxRestarts)
                    {
                        (item, passStart, i) = (start, cost, -1);
                        continue;
                    }
                    item = fractured.Item;
                    continue;
                case StagePolicy.Divine:
                    if (PlanChoices.Divine(current, target, TestData.Price) is { } divine && StageRunner.Run(current, divine, target, rng) is { } rolled)
                        (item, cost) = (rolled.Item, cost + Spent(rolled.Used));
                    continue;
                case StagePolicy.Once:
                    if (item.Rarity == "Magic" && StageRunner.Run(current, stage.Choice, target, rng) is { } promoted)
                        (item, cost) = (promoted.Item, cost + Spent(promoted.Used));
                    continue;
            }
            if (NextStep.ReachedLadders(current, target).Overlaps(stage.GoalLadders))
                continue;
            var best = PlanChoices.ForStage(current, target, stage.GoalLadders, TestData.Price, out var stageTarget);
            if (best == null || StageRunner.Run(current, best, stageTarget, rng, price: TestData.Price) is not { } run)
                break;
            (item, cost) = (run.Item, cost + Spent(run.Used));
        }
        if (AmuletLab.Reached(item, target) < goal)
            Failed++;
        return cost;
    }

    private bool IsFracturedTarget(CraftItem item) =>
        AmuletLab.Analyze(item).Mods.Any(m => m.Mod.Origin == ModOrigin.Fractured && m.Match != null && target.Ladders.Contains(m.Match.LadderKey));

    private static double Spent(Dictionary<string, double> used) =>
        PlanChoices.Sum(used.Select(x => (x.Key, x.Value)), TestData.Price) ?? double.NaN;
}
