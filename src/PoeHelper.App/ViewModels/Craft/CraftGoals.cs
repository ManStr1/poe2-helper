using System.Globalization;

namespace PoeHelper.App.ViewModels.Craft;

// Craft targets per poe2db page: ladders, "normal mod only" marks, picked tiers and minimum values.
public sealed class CraftGoals
{
    private readonly Dictionary<string, HashSet<string>> _targets = [];
    private readonly Dictionary<string, HashSet<string>> _normalOnly = [];
    private readonly Dictionary<string, Dictionary<string, int>> _tierPick = [];
    private readonly Dictionary<string, Dictionary<string, double>> _minValues = [];

    public HashSet<string> Targets(string page) => Get(_targets, page);
    public HashSet<string> NormalOnly(string page) => Get(_normalOnly, page);
    public Dictionary<string, int> TierPick(string page) => Get(_tierPick, page);
    public Dictionary<string, double> MinValues(string page) => Get(_minValues, page);

    public CraftTarget Target(ModPool pool, int topTiers) =>
        DivineOdds.WithMinValues(
            new(Targets(pool.Page), topTiers, NormalOnly(pool.Page), TierPick(pool.Page)),
            pool, MinValues(pool.Page).Where(x => Targets(pool.Page).Contains(x.Key)).ToDictionary());

    public bool SetTarget(string page, string ladder, bool on)
    {
        if (!(on ? Targets(page).Add(ladder) : Targets(page).Remove(ladder)))
            return false;
        if (!on)
        {
            NormalOnly(page).Remove(ladder);
            TierPick(page).Remove(ladder);
            MinValues(page).Remove(ladder);
        }
        return true;
    }

    public bool SetNormalOnly(string page, string ladder, bool on) => on ? NormalOnly(page).Add(ladder) : NormalOnly(page).Remove(ladder);

    public bool SetTier(string page, string ladder, int tier)
    {
        var map = TierPick(page);
        if (map.GetValueOrDefault(ladder) == tier)
            return false;
        if (tier > 0)
            map[ladder] = tier;
        else
            map.Remove(ladder);
        return true;
    }

    // False while the number is half-typed or unchanged.
    public bool SetMinValue(string page, string ladder, string text)
    {
        var map = MinValues(page);
        var trimmed = text.Trim().Replace(',', '.');
        double? value = trimmed.Length == 0 ? null
            : double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN;
        if (value is double.NaN || (map.TryGetValue(ladder, out var old) ? value == old : value == null))
            return false;
        if (value is { } min)
            map[ladder] = min;
        else
            map.Remove(ladder);
        return true;
    }

    private static T Get<T>(Dictionary<string, T> byPage, string page) where T : new()
    {
        if (!byPage.TryGetValue(page, out var value))
            byPage[page] = value = new T();
        return value;
    }
}
