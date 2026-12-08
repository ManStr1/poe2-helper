using Microsoft.Extensions.Logging.Abstractions;
using PoeHelper.Application.Ports;

namespace PoeHelper.Tests.Pricing;

public class PriceCatalogTests
{
    private const string Game = "poe2";

    [Fact]
    public async Task LoadsTheCurrentLeague()
    {
        var source = new FakeSource();
        using var catalog = Start(source);

        var status = await WaitFor(catalog, s => s.Kind == PriceStatusKind.Fresh);

        Assert.Equal("Rise of the Abyssal", catalog.League(Game));
        Assert.Equal(1, status.Entries);
        Assert.NotNull(catalog.Query(Game));
    }

    [Fact]
    public async Task FallsBackToTheCacheWhenPoeNinjaIsDown()
    {
        var source = new FakeSource { Online = false };
        using var catalog = Start(source);

        await WaitFor(catalog, s => s.Kind == PriceStatusKind.FromCache);

        Assert.NotNull(catalog.Query(Game));
    }

    [Fact]
    public async Task ChosenLeagueIsSavedAndLoaded()
    {
        var source = new FakeSource();
        var settings = new FakeSettings();
        using var catalog = Start(source, settings);
        await WaitFor(catalog, s => s.Kind == PriceStatusKind.Fresh);

        catalog.SetLeague(Game, "Standard");

        await WaitFor(catalog, _ => catalog.League(Game) == "Standard" && catalog.Query(Game) != null);
        Assert.Equal("Standard", settings.Saved[Game]);
    }

    private static PriceCatalog Start(FakeSource source, FakeSettings? settings = null)
    {
        var catalog = new PriceCatalog(source, settings ?? new FakeSettings(), new FixedClock(), NullLogger<PriceCatalog>.Instance);
        catalog.Start();
        return catalog;
    }

    private static async Task<PriceStatus> WaitFor(PriceCatalog catalog, Func<PriceStatus, bool> done)
    {
        for (var i = 0; i < 500; i++)
        {
            if (done(catalog.Status(Game)))
                return catalog.Status(Game);
            await Task.Delay(10);
        }
        throw new TimeoutException(catalog.Status(Game).ToString());
    }

    private sealed class FakeSource : IPriceSource
    {
        public bool Online { get; init; } = true;

        public Task<IReadOnlyList<string>> LeaguesAsync(NinjaGame game, CancellationToken ct) =>
            Online ? Task.FromResult<IReadOnlyList<string>>(["Rise of the Abyssal", "Standard"]) : throw new HttpRequestException("offline");

        public string? CurrentLeague(IReadOnlyList<string> leagues) => leagues.FirstOrDefault(l => l != "Standard");

        public Task<LoadedPrices> LoadAsync(NinjaGame game, string league, TimeSpan maxAge, bool offline, CancellationToken ct)
        {
            if (!Online && !offline)
                throw new HttpRequestException("offline");
            var index = new PriceIndex(game);
            index.Add(new PriceEntry("Divine Orb", null, null, null, null, null, false, 100, 1000, "Currency"));
            index.Freeze();
            return Task.FromResult(new LoadedPrices(index, league));
        }
    }

    private sealed class FakeSettings : ILeagueSettings
    {
        public Dictionary<string, string?> Saved { get; } = new();

        public IReadOnlyDictionary<string, string> ChosenLeagues() =>
            new Dictionary<string, string> { [Game] = "Rise of the Abyssal" };

        public void SaveLeague(string game, string? league) => Saved[game] = league;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime Now => new(2026, 12, 7, 12, 0, 0);
    }
}
