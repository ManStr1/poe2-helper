namespace PoeHelper.Domain.Crafting;

// Chaos that may strip a collected target: each attempt costs Chaos plus Risk x recovery, so cost per hit is
// (Chaos + Risk * recovery) / chance. Few mods mean high risk, hence variants "Exalted up to 4 / 5 / 6 mods first",
// whose odds are averaged over several random fills.
internal static class RiskyChaos
{
    private const int FillSamples = 6;

    public static IEnumerable<PlanChoice> Choices(CraftAnalysis current, CraftTarget stageTarget, IReadOnlyList<StepResult> results,
        Func<string, double?> price, PlanChoice recovery)
    {
        var item = current.Item;
        var (maxPrefixes, maxSuffixes) = CraftAnalysis.Slots(item);
        var mods = item.Mods.Count;
        var exalted = price("Exalted Orb");
        var rng = new Random(mods * 31 + stageTarget.Ladders.Count);
        foreach (var fillTo in new[] { mods, 4, 5, 6 }.Distinct().Where(n => n >= mods && n <= maxPrefixes + maxSuffixes))
        {
            var fill = fillTo - mods;
            if (fill > 0 && exalted == null)
                continue;
            Dictionary<string, (double Good, double Risk, StepResult Step)> odds;
            if (fill == 0)
                odds = results.Where(r => r.Spec?.Action == StepAction.Chaos && r.Spec.Remove == RemoveRule.Any && r.Unavailable == null && r.Risk > 1e-9)
                    .ToDictionary(r => r.Label.Literal!, r => (r.Good, r.Risk, r));
            else
            {
                var sums = new Dictionary<string, (double Good, double Risk, StepResult Step, int N)>();
                for (var k = 0; k < FillSamples; k++)
                {
                    var filled = item;
                    for (var j = 0; j < fill; j++)
                        filled = CraftSim.Apply(CraftAnalysis.Create(filled, current.Pool), new StepSpec(StepAction.Add), rng).Item;
                    foreach (var r in NextStep.Evaluate(CraftAnalysis.Create(filled, current.Pool), stageTarget, chaosOnly: true)
                                 .Where(r => r.Spec != null && r.Unavailable == null))
                    {
                        var (g, rs, _, n) = sums.GetValueOrDefault(r.Label.Literal!, (0, 0, r, 0));
                        sums[r.Label.Literal!] = (g + r.Good, rs + r.Risk, r, n + 1);
                    }
                }
                odds = sums.Where(x => x.Value.N == FillSamples).ToDictionary(x => x.Key, x => (x.Value.Good / FillSamples, x.Value.Risk / FillSamples, x.Value.Step));
            }
            foreach (var (label, (good, risk, step)) in odds)
            {
                if (good <= 0 || price(label) is not { } chaos || recovery.Cost is not { } back)
                    continue;
                var tries = 1 / good;
                // After a recovery the item is refilled with Exalted up to fillTo again.
                var refill = Math.Max(0, fillTo - mods);
                List<(string, double)> expected = [("Exalted Orb", fill + risk * tries * refill),
                    (label, tries),
                    .. recovery.Expected.Select(x => (x.Currency, x.Count * risk * tries))];
                expected = expected.Where(x => x.Item2 > 0).ToList();
                var cost = fill * (exalted ?? 0) + (chaos + risk * (back + refill * (exalted ?? 0))) * tries;
                var name = fill > 0 ? Phrase.Of(PhraseKey.FillThen, fillTo, label) : label;
                yield return new PlanChoice(step with { Label = name, Good = good, Risk = 0 }, StagePolicy.RiskyRepeat,
                    expected.GroupBy(x => x.Item1).Select(g => (g.Key, g.Sum(x => x.Item2))).ToList(), cost, fillTo, risk);
            }
        }
    }
}
