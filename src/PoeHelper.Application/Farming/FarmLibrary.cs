using PoeHelper.Application.Ports;

namespace PoeHelper.Application.Farming;

public sealed record FarmData(FarmModPool Pool, FarmRegex Regex);

// poe2db mods of waystones and tablets, loaded once per kind (the source keeps a disk cache).
public sealed class FarmLibrary(IFarmModSource source, ILogger<FarmLibrary> log)
{
    private readonly Dictionary<FarmItemKind, FarmData> _data = [];

    public FarmData? Get(FarmItemKind kind) => _data.GetValueOrDefault(kind);

    public FarmModPool? Pool(FarmItemKind kind) => Get(kind)?.Pool;

    // Null when the mods could not be loaded.
    public async Task<FarmData?> EnsureAsync(FarmItemKind kind)
    {
        if (Get(kind) is { } loaded)
            return loaded;
        try
        {
            var data = await Task.Run(async () =>
            {
                var pool = await source.LoadAsync(kind);
                return new FarmData(pool, new FarmRegex(pool));
            });
            return _data.TryAdd(kind, data) ? data : _data[kind];
        }
        catch (Exception e)
        {
            log.LogError(e, "Farm mods for {Kind} could not be loaded", kind);
            return null;
        }
    }
}
