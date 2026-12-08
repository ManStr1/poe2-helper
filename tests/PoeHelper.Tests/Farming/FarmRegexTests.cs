using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Farming;

public class FarmRegexTests
{
    private const int Min = 35;

    public static TheoryData<FarmItemKind> Kinds => new() { FarmItemKind.Waystone, FarmItemKind.Tablet };

    private static List<FarmMod> DistinctMods(FarmItemKind kind) =>
        TestData.FarmPool(kind).Mods.DistinctBy(Key).ToList();

    private static string Key(FarmMod mod) => mod.Key.ToLowerInvariant();

    [Theory]
    [MemberData(nameof(Kinds))]
    public void RegexForSingleModMatchesOnlyThatMod(FarmItemKind kind)
    {
        var regex = new FarmRegex(TestData.FarmPool(kind));
        var mods = DistinctMods(kind);

        foreach (var mod in mods)
        {
            var result = regex.Build(new FarmPart { Item = kind, Rules = [new FarmRule(mod.Key, FarmRuleMode.Want)] });
            if (result.Warnings.Count > 0)
                continue;
            var wrong = mods.Where(o => StashSearch.IsMatch(result.Text, FarmRegex.SampleItem(kind, [o])) != (Key(o) == Key(mod)));
            Assert.Empty(wrong.Select(w => $"{mod.Text} -> {result.Text}: {w.Text}"));
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void MinimumValueMatchesHigherValuesOnlyAndImportsBack(FarmItemKind kind)
    {
        var regex = new FarmRegex(TestData.FarmPool(kind));
        var mods = DistinctMods(kind);

        foreach (var mod in mods.Where(m => m.Templates.Any(t => t.Contains('#'))))
        {
            var result = regex.Build(new FarmPart { Item = kind, Rules = [new FarmRule(mod.Key, FarmRuleMode.Want, Min)] });
            if (result.Warnings.Count > 0)
                continue;
            foreach (var value in new[] { Min, Min + 1, 99, 120, 999 })
                Assert.True(StashSearch.IsMatch(result.Text, WithValue(kind, mod, value, 17)), $"{mod.Text}: {value} not matched by {result.Text}");
            foreach (var value in new[] { Min - 1, 9, 0 })
                Assert.False(StashSearch.IsMatch(result.Text, WithValue(kind, mod, value, 99)), $"{mod.Text}: {value} matched by {result.Text}");
            Assert.DoesNotContain(mods, o => Key(o) != Key(mod) && StashSearch.IsMatch(result.Text, WithValue(kind, o, 999, 999)));
            var back = regex.Import(result.Text, out _);
            Assert.Single(back.Rules);
            Assert.Equal(mod.Key, back.Rules[0].ModKey, ignoreCase: true);
            Assert.Equal(Min, back.Rules[0].Min);
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void RandomPresetsMatchExactlyTheFittingItemsAndImportBack(FarmItemKind kind)
    {
        var regex = new FarmRegex(TestData.FarmPool(kind));
        var mods = DistinctMods(kind);
        var rng = new Random(7);

        for (var trial = 0; trial < 400; trial++)
        {
            var (part, mode, set) = RandomPart(kind, mods, rng);
            var result = regex.Build(part);
            if (result.Warnings.Count > 0)
                continue;
            var keys = set.Select(Key).ToHashSet();
            for (var k = 0; k < 40; k++)
            {
                var itemMods = mods.OrderBy(_ => rng.Next()).Take(rng.Next(0, 5)).ToList();
                if (k % 4 == 0)
                    itemMods.AddRange(set.Take(rng.Next(1, set.Count + 1)));
                itemMods = itemMods.DistinctBy(Key).ToList();
                var tier = rng.Next(1, 17);
                var props = FarmMods.PropertyNames.Keys.ToDictionary(p => p, _ => rng.Next(0, 300));
                var has = itemMods.Select(Key).ToHashSet();
                var expected = mode switch { 0 => keys.Overlaps(has), 1 => keys.IsSubsetOf(has), _ => !keys.Overlaps(has) }
                               && part.Thresholds.All(p => props[p.Key] >= p.Value)
                               && (part.TierMin == 0 || tier >= part.TierMin && tier <= part.TierMax);
                Assert.Equal(expected, StashSearch.IsMatch(result.Text, FarmRegex.SampleItem(kind, itemMods, tier, props)));
            }
            AssertImportsBack(regex, part, result.Text, mode == 2 || set.Count == 1);
        }
    }

    private static void AssertImportsBack(FarmRegex regex, FarmPart part, string text, bool wantIrrelevant)
    {
        var back = regex.Import(text, out _);
        HashSet<string> Keys(FarmPart p, FarmRuleMode m) => p.Keys(m).Select(s => s.ToLowerInvariant()).ToHashSet();

        Assert.Equal(Keys(part, FarmRuleMode.Want), Keys(back, FarmRuleMode.Want));
        Assert.Equal(Keys(part, FarmRuleMode.Avoid), Keys(back, FarmRuleMode.Avoid));
        Assert.Equal(part.AnyTier ? (true, 0, 0) : (false, part.TierMin, part.TierMax), back.AnyTier ? (true, 0, 0) : (false, back.TierMin, back.TierMax));
        if (!wantIrrelevant)
            Assert.Equal(part.Want, back.Want);
        Assert.Empty(back.RawTerms);
        Assert.Equal(part.Thresholds.OrderBy(p => p.Key), back.Thresholds.OrderBy(p => p.Key));
    }

    private static (FarmPart Part, int Mode, List<FarmMod> Set) RandomPart(FarmItemKind kind, List<FarmMod> mods, Random rng)
    {
        var mode = rng.Next(3);
        var set = mods.OrderBy(_ => rng.Next()).Take(rng.Next(1, mode == 1 ? 4 : 9)).ToList();
        var part = new FarmPart
        {
            Item = kind,
            Want = mode == 1 ? FarmWant.All : FarmWant.Any,
            Rules = set.Select(m => new FarmRule(m.Key, mode == 2 ? FarmRuleMode.Avoid : FarmRuleMode.Want)).ToList(),
        };
        if (kind == FarmItemKind.Waystone && rng.Next(2) == 0)
            part.Thresholds[FarmMods.PropertyNames.Keys.ElementAt(rng.Next(FarmMods.PropertyNames.Count))] = rng.Next(1, 250);
        if (kind == FarmItemKind.Waystone && rng.Next(3) == 0)
        {
            part.TierMin = rng.Next(1, 17);
            part.TierMax = rng.Next(part.TierMin, 17);
        }
        return (part, mode, set);
    }

    private static string WithValue(FarmItemKind kind, FarmMod mod, int first, int rest)
    {
        var lines = new List<string>();
        var done = false;
        foreach (var template in mod.Templates)
        {
            var i = done ? -1 : template.IndexOf('#');
            lines.Add(i < 0 ? template.Replace("#", rest.ToString()) : template[..i] + first + template[(i + 1)..].Replace("#", rest.ToString()));
            done |= i >= 0;
        }
        return FarmRegex.SampleItem(kind, []) + string.Join("\n", lines) + "\n";
    }
}
