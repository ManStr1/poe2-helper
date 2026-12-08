using Microsoft.Extensions.Logging.Abstractions;
using PoeHelper.Application.Ports;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Pricing;

public class ClipboardPriceCheckTests
{
    [Fact]
    public void WaystonesGoToTheFarmCheck()
    {
        var check = new ClipboardPriceCheck(Catalog(loaded: false));

        Assert.IsType<FarmItemCopied>(check.Check("poe2", Waystone(), inCraft: false));
    }

    [Theory]
    [InlineData(false, CopiedNote.NotPriced)]
    [InlineData(true, CopiedNote.InCraft)]
    public void RareItemsAreNotPriced(bool inCraft, CopiedNote note)
    {
        var check = new ClipboardPriceCheck(Catalog(loaded: true));

        var result = Assert.IsType<CopiedWithoutPrice>(check.Check("poe2", Item("rare_2"), inCraft));

        Assert.Equal(note, result.Note);
    }

    [Fact]
    public void UniquesWaitForPrices()
    {
        var check = new ClipboardPriceCheck(Catalog(loaded: false));

        var result = Assert.IsType<CopiedWithoutPrice>(check.Check("poe2", Item("unique_2"), inCraft: false));

        Assert.Equal(CopiedNote.PricesLoading, result.Note);
    }

    [Fact]
    public async Task UniquesArePriced()
    {
        var catalog = Catalog(loaded: true);
        for (var i = 0; i < 500 && catalog.Query("poe2") == null; i++)
            await Task.Delay(10);
        var check = new ClipboardPriceCheck(catalog);

        var result = Assert.IsType<CopiedPriced>(check.Check("poe2", Item("unique_2"), inCraft: false));

        Assert.Equal("Unique", result.Rarity);
    }

    private static string Waystone() =>
        TestData.Items("poe2").First(i => i.Text.StartsWith("Item Class: Waystones", StringComparison.Ordinal)).Text;

    private static string Item(string prefix) =>
        TestData.Items("poe2").First(i => i.Name.StartsWith(prefix, StringComparison.Ordinal)).Text;

    private static PriceCatalog Catalog(bool loaded)
    {
        var catalog = new PriceCatalog(new FixtureSource(), new NoSettings(), new NowClock(), NullLogger<PriceCatalog>.Instance);
        if (loaded)
            catalog.Start();
        return catalog;
    }

    private sealed class FixtureSource : IPriceSource
    {
        public Task<IReadOnlyList<string>> LeaguesAsync(NinjaGame game, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<string>>(["Fixture"]);

        public string? CurrentLeague(IReadOnlyList<string> leagues) => leagues[0];

        public Task<LoadedPrices> LoadAsync(NinjaGame game, string league, TimeSpan maxAge, bool offline, CancellationToken ct) =>
            Task.FromResult(new LoadedPrices(game.Id == "poe2" ? TestData.Poe2Prices : new PriceIndex(game), league));
    }

    private sealed class NoSettings : ILeagueSettings
    {
        public IReadOnlyDictionary<string, string> ChosenLeagues() => new Dictionary<string, string>();

        public void SaveLeague(string game, string? league)
        {
        }
    }

    private sealed class NowClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }
}
