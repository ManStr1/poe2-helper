using System.Text;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Golden;

public class FarmGoldenTests
{
    public static TheoryData<FarmItemKind> Kinds => new() { FarmItemKind.Waystone, FarmItemKind.Tablet };

    [Theory]
    [MemberData(nameof(Kinds))]
    public Task ModPool(FarmItemKind kind)
    {
        var text = new StringBuilder();
        foreach (var m in TestData.FarmPool(kind).Mods)
            text.AppendLine($"{m.Kind} desecrated {m.Desecrated} tablet {m.Tablet?.ToString() ?? "-"} «{m.Name}» {m.Key}: {m.Text} | " +
                            string.Join(" ; ", m.Tiers.Select(t => string.Join(" / ", t.Lines) + (t.Rewards.Count > 0 ? " -> " + string.Join(", ", t.Rewards.Select(r => $"{r.Template}={Describe.Number(r.Value)}")) : ""))));
        return Verify(text.ToString()).UseParameters(kind);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public Task RegexImportAndTradeForRandomPresets(FarmItemKind kind)
    {
        var pool = TestData.FarmPool(kind);
        var regex = new FarmRegex(pool);
        var trade = new FarmTrade(pool, TestData.Poe2TradeStats);
        var mods = pool.Mods.DistinctBy(m => m.Key.ToLowerInvariant()).ToList();
        var rng = new Random(7);
        var text = new StringBuilder();
        for (var i = 0; i < 40; i++)
        {
            var part = RandomPart(kind, mods, rng);
            var result = regex.Build(part);
            var back = regex.Import(result.Text, out var importWarnings);
            var query = trade.Build(part);
            text.AppendLine($"## {i}: {Rules(part)}");
            text.AppendLine($"regex [{result.Length}] {result.Text}");
            text.AppendLine($"terms {string.Join(" ", result.Terms.Select(t => $"{t.Kind}:{t.Text}"))}");
            text.AppendLine($"warnings {string.Join("; ", result.Warnings.Select(w => w.Text()))}");
            text.AppendLine($"import {Rules(back)} warnings {string.Join("; ", importWarnings.Select(w => w.Text()))}");
            text.AppendLine($"trade {query.Query.ToJsonString()} warnings {string.Join("; ", query.Warnings.Select(w => w.Text()))}");
        }
        return Verify(text.ToString()).UseParameters(kind);
    }

    [Fact]
    public Task VerdictsForCorpusItems()
    {
        var text = new StringBuilder();
        foreach (var (name, itemText) in TestData.Items("poe2"))
        {
            if (CraftItem.Parse(itemText) is not { } item || FarmVerdict.KindOf(item.ItemClass) is not { } kind)
                continue;
            var pool = TestData.FarmPool(kind);
            var plain = FarmVerdict.Check(itemText, new FarmPreset(), k => TestData.FarmPool(k))!;
            text.AppendLine($"## {name}: {plain.Item} {plain.BaseType} tier {plain.Tier?.ToString() ?? "-"} tablet {plain.Tablet?.ToString() ?? "-"} unid {plain.Unidentified}");
            foreach (var m in plain.Mods)
                text.AppendLine($"  {m.Mark} {m.Mod?.Key ?? "?"}: {m.Text}");
            text.AppendLine($"  properties {string.Join(", ", FarmMods.Properties(itemText).Select(p => $"{p.Key}={Describe.Number(p.Value)}"))}");
            if (plain.Mods.FirstOrDefault(m => m.Mod != null)?.Mod is { } mod)
            {
                var want = new FarmPart { Item = kind, Tablet = plain.Tablet, Rules = [new FarmRule(mod.Key, FarmRuleMode.Want)] };
                var avoid = new FarmPart { Item = kind, Tablet = plain.Tablet, Rules = [new FarmRule(mod.Key, FarmRuleMode.Avoid)] };
                var verdict = FarmVerdict.Check(itemText, new FarmPreset { Name = "t", Parts = [avoid, want] }, k => TestData.FarmPool(k))!;
                foreach (var part in verdict.Parts)
                    text.AppendLine($"  part {Rules(part.Part)}: ok {part.Ok} problems {string.Join("; ", part.Problems.Select(p => p.Text()))} " +
                                    $"marks {string.Join(", ", part.Mods.Select(x => x.Mark))}");
                text.AppendLine($"  ok {verdict.Ok} best {(verdict.Best == null ? "-" : Rules(verdict.Best.Part))}");
            }
        }
        return Verify(text.ToString());
    }

    private static FarmPart RandomPart(FarmItemKind kind, List<FarmMod> mods, Random rng)
    {
        var mode = rng.Next(3);
        var set = mods.OrderBy(_ => rng.Next()).Take(rng.Next(1, mode == 1 ? 4 : 9)).ToList();
        var part = new FarmPart
        {
            Item = kind,
            Want = mode == 1 ? FarmWant.All : FarmWant.Any,
            Rules = set.Select(m => new FarmRule(m.Key, mode == 2 ? FarmRuleMode.Avoid : FarmRuleMode.Want, rng.Next(4) == 0 ? rng.Next(1, 60) : null)).ToList(),
        };
        if (kind == FarmItemKind.Waystone && rng.Next(2) == 0)
            part.Thresholds[FarmMods.PropertyNames.Keys.ElementAt(rng.Next(FarmMods.PropertyNames.Count))] = rng.Next(1, 250);
        if (kind == FarmItemKind.Waystone && rng.Next(3) == 0)
        {
            part.TierMin = rng.Next(1, 17);
            part.TierMax = rng.Next(part.TierMin, 17);
        }
        return part;
    }

    private static string Rules(FarmPart part) =>
        $"{part.Item} {part.Tablet?.ToString() ?? "-"} want {part.Want}/{part.WantCount} tiers {part.TierMin}-{part.TierMax} " +
        $"rules [{string.Join(", ", part.Rules.Select(r => $"{r.Mode} {r.ModKey}{(r.Min is { } min ? " >= " + min : "")}"))}] " +
        $"thresholds [{string.Join(", ", part.Thresholds.Select(t => $"{t.Key}>={t.Value}"))}] raw [{string.Join(" ", part.RawTerms)}]";
}
