using System.Globalization;
using System.Text;

namespace PoeHelper.Tests.Support;

public static class Describe
{
    public static string Number(double value) => value.ToString("G10", CultureInfo.InvariantCulture);

    public static string Number(double? value) => value is { } v ? Number(v) : "null";

    public static string Amounts(IEnumerable<(string Currency, double Count)>? items) =>
        items == null ? "null" : "[" + string.Join(", ", items.Select(x => $"{Number(x.Count)} {x.Currency}")) + "]";

    public static string Item(CraftItem item) =>
        $"{item.Rarity} ilvl {item.ItemLevel}: " + string.Join(" | ", item.Mods.Select(m => $"{m.Origin} {CraftSim.Describe(m).Text()}"));

    public static string Spec(StepSpec? spec) => spec == null
        ? "null"
        : $"{spec.Action} min {spec.MinLevel} only {spec.Only?.ToString() ?? "-"} x{spec.Count} remove {spec.Remove} " +
          $"rarity {spec.Rarity ?? "-"} lord {spec.Lord ?? "-"} essence {spec.Essence?.Name ?? "-"}/{spec.Essence?.LadderKey ?? "-"} echo {spec.Echo}";

    public static string Step(StepResult r)
    {
        var text = new StringBuilder();
        text.AppendLine($"{r.Label.Text()} [{string.Join(", ", r.Currencies)}]");
        text.AppendLine($"  good {Number(r.Good)} ({r.GoodLabel.Text()}) risk {Number(r.Risk)} repeatable {r.Repeatable} approximate {r.Approximate}");
        if (r.Unavailable != null)
            text.AppendLine($"  unavailable: {r.Unavailable.Text()}");
        if (r.Warning != null)
            text.AppendLine($"  warning: {r.Warning.Text()}");
        text.AppendLine($"  spec: {Spec(r.Spec)}");
        foreach (var (outcome, chance) in r.Outcomes)
            text.AppendLine($"  outcome {Number(chance)} {outcome}");
        if (r.Plan != null)
            text.AppendLine($"  plan: {Amounts(r.Plan)}");
        foreach (var loop in r.Loops ?? [])
            text.AppendLine($"  loop {loop.How}: {Amounts(loop.Expected)} risk {Number(loop.Risk)}");
        if (r.Loops is { Count: 0 })
            text.AppendLine("  loops: none computable");
        return text.ToString();
    }

    public static string Steps(IEnumerable<StepResult> rows) => string.Concat(rows.Select(Step));

    public static string Analysis(CraftAnalysis a)
    {
        var text = new StringBuilder();
        text.AppendLine($"{a.Item.ItemClass} / {a.Item.BaseType} {a.Item.Rarity} ilvl {a.Item.ItemLevel}: " +
                        $"prefixes {a.Prefixes}/{a.MaxPrefixes} suffixes {a.Suffixes}/{a.MaxSuffixes}");
        foreach (var info in a.Mods)
            text.AppendLine($"  {info.Mod.Kind} {info.Mod.Origin} T{info.Mod.Tier?.ToString() ?? "?"} «{info.Mod.Name}» " +
                            $"{string.Join(" / ", info.Mod.Lines)} => {info.Match?.LadderKey ?? "unmatched"} " +
                            $"T{info.Match?.Tier.ToString() ?? "?"}/{info.TierCount?.ToString() ?? "?"} best {info.BestTierAtIlvl?.ToString() ?? "?"}");
        return text.ToString();
    }

    public static string Plan(GoalPlanResult plan)
    {
        var text = new StringBuilder();
        text.AppendLine($"start {plan.Start} goal {plan.Goal} total {Number(plan.Total)} stopped {plan.Stopped?.Text() ?? "-"} " +
                        $"samples {plan.Samples} failed {plan.Failed}");
        if (plan.Spent is { Count: > 0 } spent)
            text.AppendLine($"spent {Number(spent[0])} .. {Number(spent[^1])} ({spent.Count})");
        foreach (var (stage, i) in plan.Stages.Select((s, i) => (s, i + 1)))
        {
            var c = stage.Choice;
            text.AppendLine($"{i}. {stage.Goal.Text()}: {c.Step.Label.Text()} [{c.Policy}] fill {c.FillTo} risk {Number(c.Risk)} choice {Number(c.Cost)} " +
                            $"=> reached {stage.Reached} cost {Number(stage.Cost)}");
            text.AppendLine($"   expected {Amounts(stage.Expected)}");
            text.AppendLine($"   after {Item(stage.After)}");
        }
        text.AppendLine($"totals {Amounts(plan.Totals)}");
        return text.ToString();
    }
}
