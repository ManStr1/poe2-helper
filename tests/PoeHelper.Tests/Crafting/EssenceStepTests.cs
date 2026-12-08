using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

[Trait("Category", "Statistical")]
public class EssenceStepTests
{
    private readonly AmuletLab _lab = new(5);
    private readonly HashSet<string> _life = AmuletLab.Ladders("to maximum Life");
    private readonly HashSet<string> _bodies = AmuletLab.Pool.Essence.Where(e => e.Name.EndsWith("Essence of the Body", StringComparison.Ordinal)).Select(e => e.Name).ToHashSet();

    private CraftItem MagicWithoutLife() => _lab.MagicWhere(i => !AmuletLab.Has(i, "maximum Life"), mods: 2);

    private static List<StepResult> Essences(CraftItem item, CraftTarget target) =>
        NextStep.Evaluate(AmuletLab.Analyze(item), target).Where(r => r.Spec?.Action == StepAction.Essence).ToList();

    [Fact]
    public void MagicItemGetsThreeLifeEssencesThatMakeItRare()
    {
        var essences = Essences(MagicWithoutLife(), new CraftTarget(_life));

        Assert.Equal(3, _bodies.Count);
        Assert.Equal(3, essences.Count);
        Assert.All(essences, r =>
        {
            Assert.Contains(r.Label.Text(), _bodies);
            Assert.Equal(1, r.Good);
            Assert.Equal("Rare", r.Spec!.Rarity);
        });
    }

    [Fact]
    public void GreaterEssenceInSandboxAddsRecognizedLifeTarget()
    {
        var magic = MagicWithoutLife();
        var greater = Essences(magic, new CraftTarget(_life)).First(r => r.Label.Text().StartsWith("Greater", StringComparison.Ordinal));

        var after = CraftSim.Apply(AmuletLab.Analyze(magic), greater.Spec!, _lab.Rng).Item;
        var analysis = AmuletLab.Analyze(after);

        Assert.Equal("Rare", after.Rarity);
        Assert.Equal(3, after.Mods.Count);
        Assert.Equal(1, NextStep.Reached(analysis, new CraftTarget(_life)));
        Assert.All(analysis.Mods, m => Assert.NotNull(m.Match));
    }

    [Fact]
    public void LifeAlreadyOnItemBlocksLifeEssences()
    {
        var magic = MagicWithoutLife();
        var greater = Essences(magic, new CraftTarget(_life)).First(r => r.Label.Text().StartsWith("Greater", StringComparison.Ordinal));
        var rare = CraftSim.Apply(AmuletLab.Analyze(magic), greater.Spec!, _lab.Rng).Item;
        var withLife = rare with { Rarity = "Magic", Mods = rare.Mods.Where(m => m.Lines.Any(l => l.Contains("maximum Life"))).ToList() };

        var blocked = NextStep.Evaluate(AmuletLab.Analyze(withLife), new CraftTarget(_life)).Where(r => _bodies.Contains(r.Label.Text())).ToList();

        Assert.Equal(3, blocked.Count);
        Assert.All(blocked, r => Assert.Equal(Phrase.Of(PhraseKey.EssenceFamilyTaken), r.Unavailable));
    }

    [Fact]
    public void BestTierThresholdKeepsOnlyBestTierEssences()
    {
        var pool = AmuletLab.Pool;
        var bestTier = pool.Normal.Where(m => _life.Contains(m.LadderKey) && m.Level <= AmuletLab.ItemLevel).Min(m => m.Tier);
        var bestEssences = pool.Essence.Where(e => _bodies.Contains(e.Name))
            .Count(e => pool.Normal.First(m => m.Kind == e.Kind && m.Text == e.Text).Tier == bestTier);

        Assert.Equal(bestEssences, Essences(MagicWithoutLife(), new CraftTarget(_life, 1)).Count);
    }

    [Fact]
    public void PerfectEssenceOnFullRareReplacesModOfItsKind()
    {
        var pool = AmuletLab.Pool;
        var hysteria = pool.Essence.First(e => e.PerfectEssence && e.Name == "Essence of Hysteria");
        var normal = pool.Normal.First(m => m.Kind == hysteria.Kind && m.Text == hysteria.Text);
        var full = FullRareWithout("Recouped as Life");
        var target = new CraftTarget(_life.Append(normal.LadderKey).ToHashSet());

        var row = NextStep.Evaluate(AmuletLab.Analyze(full), target).First(r => r.Label == "Essence of Hysteria");
        var sameKind = full.Mods.Where(m => m.Kind == hysteria.Kind).ToList();
        var lifeOfKind = sameKind.Count(m => m.Lines.Any(l => l.Contains("maximum Life")));

        Assert.Equal(1, row.Good);
        Assert.Null(row.Unavailable);
        Assert.Equal(lifeOfKind / (double)sameKind.Count, row.Risk, 9);
        for (var i = 0; i < 300; i++)
        {
            var result = CraftSim.Apply(AmuletLab.Analyze(full), row.Spec!, _lab.Rng).Item;
            Assert.Equal(6, result.Mods.Count);
            Assert.True(AmuletLab.Has(result, "Recouped as Life"));
            Assert.Equal(sameKind.Count, result.Mods.Count(m => m.Kind == hysteria.Kind));
        }
    }

    [Fact]
    public void AbyssalEchoesRaisesBoneChanceAndMatchesSandbox()
    {
        var rare = MagicWithoutLife() with { Rarity = "Rare" };
        var rows = NextStep.Evaluate(AmuletLab.Analyze(rare), new CraftTarget(_life));
        var bone = rows.First(r => r.Label == "Preserved Collarbone");
        var echo = rows.First(r => r.Label == "Preserved Collarbone + Abyssal Echoes");

        Assert.True(echo.Good > bone.Good);
        Assert.True(echo.Spec?.Echo);
        foreach (var row in new[] { bone, echo })
            Assert.InRange(RevealShare(rare, row) - row.Good, -0.015, 0.015);
        var withEcho = CraftSim.Apply(AmuletLab.Analyze(rare), echo.Spec!, _lab.Rng);
        var noEcho = CraftSim.Apply(AmuletLab.Analyze(rare), bone.Spec!, _lab.Rng);
        Assert.True(withEcho.RevealPool is { Count: > 3 });
        Assert.Null(noEcho.RevealPool);
        Assert.Equal(3, CraftSim.RevealOptions(withEcho.RevealPool!, _lab.Rng).Count);
    }

    private double RevealShare(CraftItem rare, StepResult row)
    {
        const int sims = 6000;
        bool HasLife(IEnumerable<AffixMod>? options) => options?.Any(o => _life.Contains(o.LadderKey)) == true;
        var seen = 0;
        for (var i = 0; i < sims; i++)
        {
            var result = CraftSim.Apply(AmuletLab.Analyze(rare), row.Spec!, _lab.Rng);
            if (HasLife(result.RevealOptions) || result.RevealPool is { } more && HasLife(CraftSim.RevealOptions(more, _lab.Rng)))
                seen++;
        }
        return seen / (double)sims;
    }

    private CraftItem FullRareWithout(string text)
    {
        while (true)
        {
            var item = MagicWithoutLife() with { Rarity = "Rare" };
            while (item.Mods.Count < 6)
                item = _lab.Apply(item, new StepSpec(StepAction.Add));
            if (!AmuletLab.Has(item, text))
                return item;
        }
    }
}
