namespace PoeHelper.Domain.Crafting;

// A bone rolls the hidden mod kind by weight; revealing offers 3 distinct ladders of that kind by weight
// (CraftSim.RevealOptions), Abyssal Echoes allows one more set.
internal sealed class BoneOutcomes(StepContext ctx)
{
    public double Hit(SlotState s, int min, AffixKind? only, bool echo) => RevealKinds(s, min, only, echo).Sum(k => k.P * (1 - k.Miss));

    public IEnumerable<(double, IReadOnlyList<AffixMod>)>? Mods(SlotState s, int min, AffixKind? only, bool echo)
    {
        var outs = new List<(double, IReadOnlyList<AffixMod>)>();
        foreach (var (p, miss, pool) in RevealKinds(s, min, only, echo))
        {
            var hits = pool.Where(ctx.DesecrateHit).ToList();
            var junk = pool.Where(m => !ctx.Hit(m)).ToList();
            double hitTotal = hits.Sum(m => m.Weight!.Value), junkTotal = junk.Sum(m => m.Weight!.Value);
            if (hitTotal > 0)
                outs.AddRange(hits.Select(m => (p * (1 - miss) * m.Weight!.Value / hitTotal, (IReadOnlyList<AffixMod>)[m])));
            if (junkTotal > 0)
                outs.AddRange(junk.Select(m => (p * miss * m.Weight!.Value / junkTotal, (IReadOnlyList<AffixMod>)[m])));
        }
        return outs.Count > 0 ? outs : null;
    }

    private List<(double P, double Miss, List<AffixMod> Pool)> RevealKinds(SlotState s, int min, AffixKind? only, bool echo)
    {
        var kinds = new List<(double, double, List<AffixMod>)>();
        if (ctx.AddOne(s, min, only) is not { } add)
            return kinds;
        foreach (var g in add.Dist.GroupBy(d => d.Mod.Kind))
        {
            var pool = ctx.Candidates(s, min, g.Key);
            var ladders = pool.GroupBy(m => m.LadderKey)
                .Select(l => (W: l.Sum(m => m.Weight!.Value), Miss: l.Where(m => !ctx.DesecrateHit(m)).Sum(m => m.Weight!.Value))).ToList();
            var total = ladders.Sum(l => l.W);
            var miss = total > 0 && ladders.Any(l => l.Miss < l.W) ? Math.Clamp(MissFrom(ladders, total, total, 3, -1, -1), 0, 1) : 1;
            kinds.Add((g.Sum(d => d.P), echo ? miss * miss : miss, pool));
        }
        return kinds;
    }

    private static double MissFrom(List<(int W, int Miss)> ladders, int total, double left, int draws, int skip1, int skip2)
    {
        if (draws == 0 || left <= total * 1e-9)
            return 1;
        double sum = 0;
        for (var i = 0; i < ladders.Count; i++)
            if (i != skip1 && i != skip2 && ladders[i].Miss > 0)
                sum += ladders[i].Miss / left * MissFrom(ladders, total, left - ladders[i].W, draws - 1, skip1 < 0 ? i : skip1, skip1 < 0 ? -1 : i);
        return sum;
    }
}
