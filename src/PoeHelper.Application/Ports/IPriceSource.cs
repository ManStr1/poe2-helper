namespace PoeHelper.Application.Ports;

public sealed record LoadedPrices(PriceIndex Index, string Info);

public interface IPriceSource
{
    Task<IReadOnlyList<string>> LeaguesAsync(NinjaGame game, CancellationToken ct);

    string? CurrentLeague(IReadOnlyList<string> leagues);

    // offline: only the disk cache, whatever its age.
    Task<LoadedPrices> LoadAsync(NinjaGame game, string league, TimeSpan maxAge, bool offline, CancellationToken ct);
}
