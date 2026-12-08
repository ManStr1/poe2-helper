using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Ninja;

public sealed class NinjaPriceSource(string cacheDir) : IPriceSource
{
    public async Task<IReadOnlyList<string>> LeaguesAsync(NinjaGame game, CancellationToken ct) =>
        await NinjaClient.LeaguesAsync(game).WaitAsync(ct);

    public string? CurrentLeague(IReadOnlyList<string> leagues) => NinjaClient.CurrentLeague(leagues);

    public async Task<LoadedPrices> LoadAsync(NinjaGame game, string league, TimeSpan maxAge, bool offline, CancellationToken ct)
    {
        var (index, info) = await NinjaClient.LoadAsync(game, league, cacheDir, maxAge, offline).WaitAsync(ct);
        return new LoadedPrices(index, info);
    }
}
