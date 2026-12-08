using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Pricing;

public class NinjaLeaguesTests
{
    [Fact]
    public void BetweenLeaguesOnlyStandardAndHardcoreAreListed()
    {
        var leagues = NinjaClient.ParseLeagues(File.ReadAllText(TestData.PathOf("ninja", "index-state-poe2.json")));

        Assert.Equal(["Standard", "Hardcore"], leagues);
        Assert.Equal("Standard", NinjaClient.CurrentLeague(leagues));
    }

    [Fact]
    public void TemporarySoftcoreLeagueWins() =>
        Assert.Equal("Forbidden Rites", NinjaClient.CurrentLeague(["Forbidden Rites", "HC Forbidden Rites", "Standard", "Hardcore"]));

    [Fact]
    public void PrivateLeaguesAreSkipped()
    {
        const string json = """
            {"economyLeagues":[{"name":"Mine (PL1)","isPrivate":true},{"name":"Standard","isPrivate":false}]}
            """;

        Assert.Single(NinjaClient.ParseLeagues(json), "Standard");
    }

    [Fact]
    public void NoLeagueWithoutStandard() =>
        Assert.Null(NinjaClient.CurrentLeague(["Hardcore"]));
}
