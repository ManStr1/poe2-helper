using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Crafting;

public class ModSearchTests
{
    [Theory]
    [InlineData("life max", "+# to maximum Life")]
    [InlineData("maximum life", "+# to maximum Life")]
    [InlineData("fire res", "+#% to Fire Resistance")]
    [InlineData("inc phys dmg", "#% increased Physical Damage")]
    [InlineData("es", "+# to maximum Energy Shield")]
    [InlineData("ms", "#% increased Movement Speed")]
    [InlineData("attk spd", "#% increased Attack Speed")]
    [InlineData("дшау ьфч", "+# to maximum Life")]
    public void FindsByWordsAbbreviationsAndRussianLayout(string query, string text) =>
        Assert.True(new ModSearch(query).Matches(text));

    [Theory]
    [InlineData("cold res", "+#% to Fire Resistance")]
    [InlineData("mana", "+# to maximum Life")]
    [InlineData("es", "#% increased Attack Speed")]
    public void IgnoresUnrelatedMods(string query, string text) =>
        Assert.False(new ModSearch(query).Matches(text));

    [Fact]
    public void LifeMaxOnRingsFindsOnlyLifeMods()
    {
        var search = new ModSearch("life max");
        var found = TestData.ModPool("Rings").Normal.Where(m => search.Matches(m.Text, m.Name)).Select(m => m.Template).Distinct().ToList();

        Assert.NotEmpty(found);
        Assert.All(found, t => Assert.Contains("Life", t, StringComparison.Ordinal));
    }
}
