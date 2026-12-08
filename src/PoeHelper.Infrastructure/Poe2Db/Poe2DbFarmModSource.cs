using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Poe2Db;

public sealed class Poe2DbFarmModSource(string cacheDir, TimeSpan maxAge) : IFarmModSource
{
    public Task<FarmModPool> LoadAsync(FarmItemKind kind, CancellationToken ct = default) =>
        Poe2DbFarmMods.LoadAsync(kind, cacheDir, maxAge, ct);
}
