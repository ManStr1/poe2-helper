using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

public class ModPoolSectionsTests
{
    private static readonly string[] TableSections = ["normal", "desecrated", "essence", "perfect_essence"];
    private static readonly string[] NonCraftSections = ["corrupted", "corruption_upgrade", "socketable", "bonded"];

    public static TheoryData<string> Pages
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var page in TestData.ModPoolPages())
                data.Add(page);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void EveryPageHasNamedSectionsAndBaseMods(string page)
    {
        var pool = TestData.ModPool(page);

        Assert.Contains(pool.Sections, s => s.Key == "normal");
        Assert.DoesNotContain(pool.Sections, s => AffixSources.Category(s.Key).Label == s.Key);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void OtherModsAreOnlyAffixesOfSpecialSections(string page)
    {
        var pool = TestData.ModPool(page);

        Assert.All(pool.Others, m =>
        {
            Assert.Equal(AffixSource.Other, m.Source);
            Assert.DoesNotContain(m.Category, TableSections);
            Assert.DoesNotContain(m.Category, NonCraftSections);
        });
    }

    [Fact]
    public void AmuletsHaveBreachAndArmoursHaveAugments()
    {
        Assert.Contains(TestData.ModPool("Amulets").Others, m => m.Category.StartsWith("breach", StringComparison.Ordinal));
        Assert.Contains(TestData.ModPool("Body_Armours_dex").Sections, s => s.Key == "socketable");
    }

    [Fact]
    public void EssenceRowHasSingleLadder()
    {
        var split = AmuletLab.Pool.Essence
            .GroupBy(m => (m.Kind, m.Template, m.PerfectEssence))
            .Where(g => g.Select(m => m.LadderKey).Distinct().Count() > 1);

        Assert.Empty(split);
    }

    [Fact]
    public void CraftedEssenceModAndLordModWithSameTextAreDifferentLadders()
    {
        var pool = AmuletLab.Pool;
        var enhancement = pool.Essence.First(m => m.Name == "Perfect Essence of Enhancement");
        var amanamu = pool.Desecrated.First(m => m.Text.Contains("Global Armour, Evasion and Energy Shield", StringComparison.Ordinal));

        Assert.NotEqual(enhancement.LadderKey, amanamu.LadderKey);
    }

    [Fact]
    public void EssenceModPresentInBaseSharesBaseLadder()
    {
        var pool = AmuletLab.Pool;
        var body = pool.Essence.First(m => m.Name.Contains("Essence of the Body", StringComparison.Ordinal) && m.Text.Contains("maximum Life", StringComparison.Ordinal));

        Assert.Contains(pool.Normal, m => m.LadderKey == body.LadderKey);
    }

    [Fact]
    public void PerfectEssenceModFromGameIsRecognizedByText()
    {
        var ring = CraftItem.Parse("Item Class: Rings\nRarity: Rare\nTest Loop\nSapphire Ring\n--------\nItem Level: 80\n--------\n" +
                                   "{ Crafted Prefix Modifier \"Essences\" — Mana — 20% Increased }\n6(4-6)% increased maximum Mana\n")!;

        var match = CraftAnalysis.Create(ring, TestData.ModPool("Rings")).Mods[0].Match;

        Assert.Equal("Perfect Essence of the Mind", match?.Name);
    }
}
