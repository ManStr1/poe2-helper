namespace PoeHelper.Domain.Crafting;

// Depth-first search over target orders. Each stage takes the cheapest safe action for one more target; the item after
// a stage is one sandbox run of it. Greedy "cheap first" leaves the rare target for last, when there is more to protect,
// so the most expensive target goes first and other orders are tried while the evaluation budget lasts.
internal sealed class PlanSearch
{
    private const int EvaluateBudget = 12;
    private static readonly Phrase DivineGoal = Phrase.Of(PhraseKey.DivineGoal);

    private readonly CraftAnalysis _analysis;
    private readonly CraftTarget _target;
    private readonly int _goal;
    private readonly Func<string, double?> _price;
    private readonly int _seed;
    private readonly CancellationToken _ct;
    private readonly bool _fracture;
    private readonly bool _restart;
    private readonly Random _rng;
    private readonly int _start;
    private readonly List<TargetGroup> _groups;
    private readonly List<PlanStage> _stages = [];
    private int _budget = EvaluateBudget;
    private GoalPlanResult? _best;
    private GoalPlanResult? _partial;

    public PlanSearch(CraftAnalysis analysis, CraftTarget target, int goal, Func<string, double?> price, int seed, bool fracture,
        CancellationToken ct)
    {
        _analysis = analysis;
        _target = target;
        _goal = goal;
        _price = price;
        _seed = seed;
        _ct = ct;
        _fracture = fracture;
        _restart = analysis.Item.Rarity == "Normal";
        _rng = new Random(seed);
        _start = NextStep.Reached(analysis, target);
        _groups = PlanTargets.Groups(analysis, target);
    }

    private ModPool Pool => _analysis.Pool;

    public GoalPlanResult Build()
    {
        Search(_analysis, 0);
        var path = _best ?? _partial;
        if (path == null || path.Stages.Count == 0)
            return path ?? new GoalPlanResult(_start, _goal, [], 0, Phrase.Of(PhraseKey.SandboxMissedGoal));
        // Divine rerolls every value, so value thresholds are met at the very end.
        if (path.Stopped == null && PlanChoices.Divine(CraftAnalysis.Create(path.Stages[^1].After, Pool), _target, _price, evenIfMet: true) is { } divine)
            path = path with
            {
                Stages = [.. path.Stages,
                    new PlanStage(divine, path.Stages[^1].Reached, path.Stages[^1].After, DivineGoal, new HashSet<string>(),
                    divine.Cost!.Value, divine.Expected)],
                Total = path.Total + divine.Cost!.Value,
            };
        // Every order was scored by one random run, so the cheapest is a lucky one: average several runs of it.
        return new PlanAverager(_analysis, _target, path, _price, _seed, _goal, _restart, _ct).Average();
    }

    private void Search(CraftAnalysis current, double cost)
    {
        _ct.ThrowIfCancellationRequested();
        var collected = NextStep.ReachedLadders(current, _target);
        if (collected.Count >= _goal)
        {
            if (_best == null || cost < _best.Total)
                _best = new GoalPlanResult(_start, _goal, [.. _stages], cost, null);
            return;
        }
        if (_best != null && cost >= _best.Total)
            return;
        var (children, why) = Children(current, collected);
        PlanStage? fractureStage = null;
        if (_fracture && FracturePlan.Choice(current, _target, _goal, _price, cost, _restart) is { } fc)
            fractureStage = new PlanStage(fc, 0, current.Item, FracturePlan.Goal(fc, _restart), new HashSet<string>(), fc.Cost!.Value, fc.Expected);
        if (children.Count == 0 && fractureStage == null)
        {
            why ??= Phrase.Of(PhraseKey.NoSafeAction);
            if (_partial == null || _stages.Count > _partial.Stages.Count || (_stages.Count == _partial.Stages.Count && cost < _partial.Total))
                _partial = new GoalPlanResult(_start, _goal, [.. _stages], cost, why);
            return;
        }
        var first = true;
        if (fractureStage != null && TypicalFracture(current) is { } fr &&
            (fr.Hit || (!_restart && PlanTargets.MaxTargets(CraftAnalysis.Create(fr.Item, Pool), _target) >= _goal)))
        {
            first = false;
            var after = CraftAnalysis.Create(fr.Item, Pool);
            Descend(fractureStage with { Reached = NextStep.Reached(after, _target), After = fr.Item }, after, cost + fractureStage.Cost);
        }
        foreach (var (choice, stageTarget, g) in children.OrderByDescending(c => c.Choice.Cost))
        {
            if (!first && _budget <= 0)
                break;
            first = false;
            if (TypicalRun(current, choice, stageTarget, g) is not { } done)
                continue;
            var after = CraftAnalysis.Create(done.Item, Pool);
            Descend(new PlanStage(choice, NextStep.Reached(after, _target), done.Item, g.Text, g.Ladders, choice.Cost!.Value, choice.Expected),
                after, cost + choice.Cost!.Value);
        }
    }

    private void Descend(PlanStage stage, CraftAnalysis after, double cost)
    {
        _stages.Add(stage);
        Search(after, cost);
        _stages.RemoveAt(_stages.Count - 1);
    }

    // Every uncollected target is a candidate next stage; actions are evaluated in parallel (pure, the pool is read-only).
    private (List<(PlanChoice Choice, CraftTarget Target, TargetGroup Goal)> Children, Phrase? Why) Children(CraftAnalysis current,
        IReadOnlySet<string> collected)
    {
        var children = new List<(PlanChoice Choice, CraftTarget Target, TargetGroup Goal)>();
        Phrase? why = null;
        var white = current.Item.Rarity == "Normal";
        var open = _groups.Where(g => !g.Ladders.Overlaps(collected)).ToList();
        _budget -= open.Count;
        var recovery = PlanChoices.Recovery(current, _target, _price);
        var evaluated = open.AsParallel().AsOrdered().WithCancellation(_ct).Select(g =>
        {
            var stageTarget = _target with { Ladders = collected.Concat(g.Ladders).ToHashSet() };
            return (Group: g, Target: stageTarget, Choices: PlanChoices.All(current, stageTarget, _price, white, recovery));
        }).ToList();
        foreach (var (g, stageTarget, choices) in evaluated)
        {
            if (choices.Where(c => c.Cost != null).MinBy(c => c.Cost!.Value) is { } choice)
                children.Add((choice, stageTarget, g));
            else
                why ??= choices.Count > 0 ? Phrase.Of(PhraseKey.NoCurrencyPrices) : null;
        }
        if (current.Item.Rarity == "Magic" && _price("Regal Orb") is { } regal)
            children.Add((new PlanChoice(new StepResult("Regal Orb", ["Regal Orb"], 1, 0, StepGoal.MakeRare, null, [], false,
                    Spec: new StepSpec(StepAction.Add, Rarity: "Rare")), StagePolicy.Once, [("Regal Orb", 1)], regal),
                _target with { Ladders = collected.ToHashSet() }, new TargetGroup([], Phrase.Of(PhraseKey.MakeRareGoal))));
        return (children, why);
    }

    // A lucky run (two targets at once) would leave the path without a stage for the second one,
    // and repeated runs would not reach the goal: prefer a run that adds exactly one target.
    private StageRun? TypicalRun(CraftAnalysis current, PlanChoice choice, CraftTarget stageTarget, TargetGroup g)
    {
        var reachedNow = NextStep.Reached(current, _target);
        StageRun? run = null;
        for (var k = 0; k < 8; k++)
        {
            if (StageRunner.Run(current, choice, stageTarget, _rng, _price, ct: _ct) is not { } attempt)
                continue;
            run = attempt;
            if (g.Ladders.Count == 0 || NextStep.Reached(CraftAnalysis.Create(attempt.Item, Pool), _target) <= reachedNow + 1)
                break;
        }
        return run;
    }

    private (CraftItem Item, Dictionary<string, double> Used, bool Hit)? TypicalFracture(CraftAnalysis current)
    {
        var before = NextStep.Reached(current, _target);
        for (var k = 0; k < 20; k++)
            if (FracturePlan.Run(current, _target, _restart ? 200 : 1, _rng, _ct) is { } run &&
                NextStep.Reached(CraftAnalysis.Create(run.Item, Pool), _target) == before)
                return run;
        return null;
    }
}
