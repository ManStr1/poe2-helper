namespace PoeHelper.Domain.Zones;

// Layout: a fact from game data about exit sides (by layout topology); null when unknown.
public sealed record ZoneInfo(string Code, string Act, string Name, string Notes, IReadOnlyList<string> Images, string? Layout = null);

public sealed class ZoneGuide
{
    private readonly Dictionary<string, ZoneInfo> _zones;

    public ZoneGuide(IEnumerable<ZoneInfo> zones, string source, string license, string imageBase)
    {
        _zones = zones.ToDictionary(z => z.Code, StringComparer.OrdinalIgnoreCase);
        Source = source;
        License = license;
        ImageBase = imageBase;
    }

    public string Source { get; }
    public string License { get; }
    public string ImageBase { get; }
    public int Count => _zones.Count;

    // null for towns, hideouts and maps. Cruel acts of older versions (C_G1_4, C_G3_16_) share the normal layouts.
    public ZoneInfo? Find(string areaCode)
    {
        if (_zones.TryGetValue(areaCode, out var zone))
            return zone;
        var code = areaCode.StartsWith("C_", StringComparison.OrdinalIgnoreCase) ? areaCode[2..] : areaCode;
        code = code.TrimEnd('_');
        return _zones.GetValueOrDefault(code);
    }

    public static bool IsTown(string areaCode) =>
        areaCode.Contains("town", StringComparison.OrdinalIgnoreCase) || areaCode.StartsWith("Hideout", StringComparison.OrdinalIgnoreCase);
}
