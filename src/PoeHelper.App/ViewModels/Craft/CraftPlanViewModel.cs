using System.Globalization;
using System.Windows;

namespace PoeHelper.App.ViewModels.Craft;

// "Plan to all targets": stages with the best action at each and the total, computed in the background.
public sealed partial class CraftPlanViewModel(CraftState state, CraftPricing pricing) : ObservableObject, IDisposable
{
    private CancellationTokenSource? _cts;
    private bool _syncingGoal;

    [ObservableProperty]
    private Visibility _visibility = Visibility.Collapsed;

    [ObservableProperty]
    private IReadOnlyList<int> _goals = [];

    [ObservableProperty]
    private int _goalIndex = -1;

    [ObservableProperty]
    private IReadOnlyList<TextPart> _text = [];

    [ObservableProperty]
    private IReadOnlyList<TextPart> _total = [];

    public Visibility GoalChoiceVisibility => Goals.Count > 1 ? Visibility.Visible : Visibility.Collapsed;

    partial void OnGoalsChanged(IReadOnlyList<int> value) => OnPropertyChanged(nameof(GoalChoiceVisibility));

    partial void OnGoalIndexChanged(int value)
    {
        if (!_syncingGoal && value >= 0)
            Show(state.Analysis());
    }

    public void Show(CraftAnalysis? analysis)
    {
        _cts?.Cancel();
        _cts = null;
        var target = analysis == null ? null : state.Target(analysis.Pool);
        if (analysis == null || analysis.Item.Corrupted || target == null || target.Ladders.Count == 0)
        {
            Visibility = Visibility.Collapsed;
            return;
        }
        var reached = NextStep.Reached(analysis, target);
        var max = PlanTargets.MaxTargets(analysis, target);
        if (max - reached < 2)
        {
            Visibility = Visibility.Collapsed;
            return;
        }
        // From "current + 2" (+1 is the next step itself) up to all that fit; the choice is kept.
        int? previous = GoalIndex >= 0 && GoalIndex < Goals.Count ? Goals[GoalIndex] : null;
        var goal = previous is { } p && p >= reached + 2 && p <= max ? p : max;
        _syncingGoal = true;
        Goals = Enumerable.Range(reached + 2, max - reached - 1).ToList();
        GoalIndex = goal - reached - 2;
        _syncingGoal = false;
        Visibility = Visibility.Visible;
        Total = [];
        var query = pricing.Query;
        if (query == null)
        {
            Text = [Strings.Plan_NoPrices];
            return;
        }
        Text = [UiText.Format(Strings.Plan_Computing, goal)];
        var cts = _cts = new CancellationTokenSource();
        _ = BuildAsync(analysis, target, goal, query, cts.Token);
    }

    private async Task BuildAsync(CraftAnalysis analysis, CraftTarget target, int goal, PriceQuery query, CancellationToken ct)
    {
        double? Price(string name) => CraftPricing.CurrencyCost([name], query);
        try
        {
            var plan = await Task.Run(() => GoalPlan.Build(analysis, target, goal, Price, ct: ct), ct);
            if (!ct.IsCancellationRequested)
                ShowResult(plan, query);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            Text = [Strings.Plan_Failed + e.GetBaseException().Message];
        }
    }

    private void ShowResult(GoalPlanResult plan, PriceQuery query)
    {
        IReadOnlyList<TextPart> Money(double value) => pricing.Money(value, query);
        static string Count(double n) => n.ToString(n < 10 ? "0.#" : "0", CultureInfo.InvariantCulture);
        var parts = new List<TextPart>();
        foreach (var (stage, i) in plan.Stages.Select((s, i) => (s, i)))
        {
            var what = stage.GoalLadders.Count == 0
                ? $"{stage.Choice.Step.Label.Text()} — {stage.Goal.Text()}"
                : $"«{stage.Goal.Text()}»: {stage.Choice.Step.Label.Text()}{How(stage.Choice)}";
            parts.AddRange([$"{(i > 0 ? "\n" : "")}{i + 1}. {what} — ≈ ",
                .. Money(stage.Cost),
                UiText.Format(Strings.Plan_StageReached, stage.Reached, string.Join(", ", stage.Expected.Select(x => $"{Count(x.Count)} {x.Currency}")))]);
        }
        if (plan.Stopped != null)
            parts.Add(UiText.Format(Strings.Plan_Stopped, (parts.Count > 0 ? "\n" : ""), plan.Stopped.Text()));
        else if (plan.Failed > 0)
            parts.Add(UiText.Format(Strings.Plan_SomeRunsFailed, plan.Failed, plan.Samples));
        if (plan.Stopped == null && plan.Spent is { Count: >= 2 } spent)
            parts.AddRange([UiText.Format(Strings.Plan_SpentFrom, spent.Count),
                .. Money(spent[0]),
                Strings.Plan_SpentTo,
                .. Money(spent[^1]),
                Strings.Plan_LuckMatters]);
        Text = parts;
        Total = plan.Stages.Count == 0 ? []
            : plan.Stopped == null ? ["≈ ", .. Money(plan.Total), UiText.Format(Strings.Plan_TotalToGoal, plan.Goal)]
            : ["≈ ", .. Money(plan.Total), UiText.Format(Strings.Plan_TotalToReached, plan.Stages[^1].Reached)];
    }

    private static string How(PlanChoice choice) => choice.Policy switch
    {
        StagePolicy.AnnulLoop when choice.Step.Unavailable == NextStep.NoSlots => Strings.Plan_How_AnnulFirst,
        StagePolicy.AnnulLoop => Strings.Plan_How_Annul,
        StagePolicy.AnnulKindLoop when choice.Step.Unavailable == NextStep.NoSlots =>
            Strings.Plan_How_AnnulKindFirst,
        StagePolicy.AnnulKindLoop => Strings.Plan_How_AnnulKind,
        StagePolicy.LightLoop => Strings.Plan_How_Light,
        StagePolicy.Repeat => Strings.Plan_How_ToHit,
        StagePolicy.RiskyRepeat => UiText.Format(Strings.Plan_How_Risky, choice.Risk * 100),
        StagePolicy.Fresh when choice.Step.Good < 1 - 1e-9 => Strings.Plan_How_Fresh,
        _ => "",
    };

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
