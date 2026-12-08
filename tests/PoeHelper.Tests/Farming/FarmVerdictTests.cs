using System.Text.RegularExpressions;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Farming;

public class FarmVerdictTests
{
    public static TheoryData<string> Samples
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var (name, text) in AllSamples())
                if (CraftItem.Parse(text) is { } item && FarmVerdict.KindOf(item.ItemClass) != null)
                    data.Add(name);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void PresetsWithKnownOutcomeAgreeWithVerdict(string sample)
    {
        var text = AllSamples().First(s => s.Name == sample).Text;
        var kind = FarmVerdict.KindOf(CraftItem.Parse(text)!.ItemClass)!.Value;
        FarmVerdict? Run(params FarmPart[] parts) => FarmVerdict.Check(text, new FarmPreset { Name = "t", Parts = [.. parts] }, TestData.FarmPool);
        var plain = FarmVerdict.Check(text, new FarmPreset(), TestData.FarmPool)!;
        FarmPart Part() => new() { Item = kind, Tablet = plain.Tablet };

        Assert.Null(plain.Best);
        Expect(Run(Part()), true);
        Assert.Null(Run(new FarmPart { Item = kind == FarmItemKind.Waystone ? FarmItemKind.Tablet : FarmItemKind.Waystone })?.Best);
        if (plain.Mods.FirstOrDefault(m => m.Mod != null)?.Mod is { } mod && !plain.Unidentified)
            CheckModRules(plain, mod, Part, Run);
        var missing = TestData.FarmPool(kind).Mods.FirstOrDefault(m => (m.Tablet == null || m.Tablet == plain.Tablet) && plain.Mods.All(x => x.Mod?.Key != m.Key));
        if (missing != null)
            Expect(Run(With(Part(), new FarmRule(missing.Key, FarmRuleMode.Want))), false, plain.Unidentified ? "не опознан" : "нет нужных");
        if (plain.Tablet is { } tablet)
        {
            Assert.Null(Run(new FarmPart { Item = kind, Tablet = tablet == TabletType.Ritual ? TabletType.Breach : TabletType.Ritual })?.Best);
            Expect(Run(new FarmPart { Item = kind }), true);
        }
        if (plain.Tier is { } tier)
        {
            Expect(Run(new FarmPart { Item = kind, TierMin = tier == 16 ? 15 : tier + 1, TierMax = tier == 16 ? 15 : tier + 1 }), false, "тир");
            Expect(Run(new FarmPart { Item = kind, TierMin = tier, TierMax = tier }), true);
        }
        if (kind == FarmItemKind.Waystone)
        {
            var pack = (int)FarmMods.Properties(text).GetValueOrDefault(FarmRewardKind.PackSize);
            Expect(Run(new FarmPart { Item = kind, Thresholds = { [FarmRewardKind.PackSize] = pack + 1 } }), false, "Pack Size");
            if (pack >= 1)
                Expect(Run(new FarmPart { Item = kind, Thresholds = { [FarmRewardKind.PackSize] = pack } }), true);
        }
    }

    private static void CheckModRules(FarmVerdict plain, FarmMod mod, Func<FarmPart> part, Func<FarmPart[], FarmVerdict?> run)
    {
        var want = With(part(), new FarmRule(mod.Key, FarmRuleMode.Want));
        var avoid = With(part(), new FarmRule(mod.Key, FarmRuleMode.Avoid));
        Expect(run([want]), true);
        Expect(run([avoid]), false, "запрещён");
        var both = run([avoid, want]);
        Expect(both, true);
        Assert.Same(want, both!.Best!.Part);
        var lines = plain.Mods.First(m => m.Mod == mod).Text.Split(" / ");
        if (FarmMods.FirstValue(lines) is { } value && value >= 1 && value == Math.Floor(value))
        {
            Expect(run([With(part(), new FarmRule(mod.Key, FarmRuleMode.Want, (int)value))]), true);
            Expect(run([With(part(), new FarmRule(mod.Key, FarmRuleMode.Want, (int)value + 1))]), false, "мало:");
        }
    }

    private static FarmPart With(FarmPart part, FarmRule rule)
    {
        part.Rules.Add(rule);
        return part;
    }

    private static void Expect(FarmVerdict? verdict, bool ok, string? problem = null)
    {
        Assert.NotNull(verdict);
        Assert.Equal(ok, verdict.Ok);
        if (problem != null)
            Assert.Contains(verdict.Best!.Problems, p => p.Text().Contains(problem));
    }

    private static IEnumerable<(string Name, string Text)> AllSamples() =>
        TestData.Items("poe2").Append(("synthetic-breach-tablet", SyntheticBreachTablet()));

    private static string SyntheticBreachTablet()
    {
        var pool = TestData.FarmPool(FarmItemKind.Tablet);
        var own = pool.Mods.First(m => m.Tablet == TabletType.Breach && !m.Desecrated);
        var common = pool.Mods.First(m => m.Tablet == null && !m.Desecrated && m.Kind != own.Kind);
        string Block(FarmMod m) => $"{{ {(m.Kind == AffixKind.Prefix ? "Prefix" : "Suffix")} Modifier{(string.IsNullOrEmpty(m.Name) ? "" : $" \"{m.Name}\"")} (Tier: 1) }}\n" +
            string.Join("\n", m.Tiers[^1].Lines.Select(l => Regex.Replace(l, @"\((-?\d+)[–-](-?\d+)\)", "$2($1-$2)")));
        return "Item Class: Tablet\nRarity: Magic\nBreach Tablet of Test\n--------\nUses Remaining: 10\n--------\nItem Level: 80\n--------\n" +
               Block(own) + "\n" + Block(common) + "\n--------\nCan be used in a Map Device.\n";
    }
}
