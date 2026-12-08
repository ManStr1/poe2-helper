using System.Globalization;
using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Crafting;

// Divine Orb towards value thresholds (the first number of a mod: "Life at least 90"). A tier whose maximum is below
// the threshold is not a target. Divine rerolls all values uniformly within their tiers and keeps fractured mods
// (true in PoE 1, assumed for PoE 2); the chance of one Divine is the product over all thresholds on the item.
public static partial class DivineOdds
{
    // poe2db range: "(10–19)".
    [GeneratedRegex(@"\((?<a>-?\d+(?:\.\d+)?)[–-](?<b>-?\d+(?:\.\d+)?)\)")]
    private static partial Regex Range();

    // Ctrl+Alt+C roll: "+15(10-19)".
    [GeneratedRegex(@"(?<v>-?\d+(?:\.\d+)?)\((?<a>-?\d+(?:\.\d+)?)[–-](?<b>-?\d+(?:\.\d+)?)\)")]
    private static partial Regex Rolled();

    private static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    private static int Digits(string s) => s.IndexOf('.') is var i and >= 0 ? s.Length - i - 1 : 0;

    public static (double Lo, double Hi, int Digits)? FirstRange(string text)
    {
        if (Range().Match(text) is not { Success: true } m)
            return null;
        var (a, b) = (D(m.Groups["a"].Value), D(m.Groups["b"].Value));
        return (Math.Min(a, b), Math.Max(a, b), Math.Max(Digits(m.Groups["a"].Value), Digits(m.Groups["b"].Value)));
    }

    public static (double Value, double Lo, double Hi, int Digits)? FirstRoll(IEnumerable<string> lines)
    {
        foreach (var line in lines)
            if (Rolled().Match(line) is { Success: true } m)
            {
                var (a, b) = (D(m.Groups["a"].Value), D(m.Groups["b"].Value));
                return (D(m.Groups["v"].Value), Math.Min(a, b), Math.Max(a, b), Math.Max(Digits(m.Groups["a"].Value), Digits(m.Groups["b"].Value)));
            }
        return null;
    }

    // Integer ranges are counted by distinct values.
    public static double Chance(double lo, double hi, int digits, double min)
    {
        if (min <= lo)
            return 1;
        if (min > hi)
            return 0;
        if (digits == 0)
            return (hi - Math.Ceiling(min) + 1) / (hi - lo + 1);
        return hi > lo ? (hi - min) / (hi - lo) : 1;
    }

    // ValueTier: the worst tier of each ladder whose maximum reaches the threshold (0 when none does).
    public static CraftTarget WithMinValues(CraftTarget target, ModPool pool, IReadOnlyDictionary<string, double> mins)
    {
        if (mins.Count == 0)
            return target;
        var valueTier = new Dictionary<string, int>();
        foreach (var (ladder, min) in mins)
        {
            var tiers = pool.Normal.Concat(pool.Desecrated).Where(m => m.LadderKey == ladder).ToList();
            if (tiers.Count > 0)
                valueTier[ladder] = tiers.Where(m => FirstRange(m.Text) is { } r && r.Hi >= min).Select(m => m.Tier).DefaultIfEmpty(0).Max();
        }
        return target with { MinValue = mins, ValueTier = valueTier };
    }

    // null: no thresholds on the item.
    public static (double Chance, bool Met)? Odds(CraftAnalysis analysis, CraftTarget target)
    {
        if (target.MinValue is not { Count: > 0 } mins)
            return null;
        var reached = NextStep.ReachedLadders(analysis, target);
        double chance = 1;
        var met = true;
        var count = 0;
        foreach (var info in analysis.Mods)
        {
            if (info.Match is not { } match || !reached.Contains(match.LadderKey) || !mins.TryGetValue(match.LadderKey, out var min))
                continue;
            var roll = FirstRoll(info.Mod.Lines);
            var range = roll is { } r ? (r.Lo, r.Hi, r.Digits) : FirstRange(match.Text);
            if (range is not { } span)
                continue;
            count++;
            var ok = roll is { } now && now.Value >= min - 1e-9;
            met &= ok;
            chance *= info.Mod.Origin == ModOrigin.Fractured ? (ok ? 1 : 0) : Chance(span.Lo, span.Hi, span.Digits, min);
        }
        return count == 0 ? null : (chance, met);
    }
}
