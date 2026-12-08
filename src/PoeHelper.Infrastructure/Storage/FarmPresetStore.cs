using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoeHelper.Infrastructure.Storage;

// A single preset can be shared as a "poeprice-farm:base64(JSON)" string, e.g. pasted in a chat.
public static class FarmPresetStore
{
    public const string SharePrefix = "poeprice-farm:";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions Compact = new(Json) { WriteIndented = false };

    // A corrupted file is kept next to it as .bad.
    public static List<FarmPreset> Load(string path)
    {
        if (!File.Exists(path))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<FarmPreset>>(File.ReadAllText(path), Json)?.Select(Normalize).ToList() ?? [];
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".bad", overwrite: true);
            return [];
        }
    }

    public static void Save(string path, IEnumerable<FarmPreset> presets)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(presets.ToList(), Json));
        File.Move(tmp, path, overwrite: true);
    }

    public static string Export(FarmPreset preset) =>
        SharePrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(preset, Compact)));

    // The prefix is optional; null when the text is not a preset.
    public static FarmPreset? Import(string text)
    {
        var s = text.Trim();
        if (s.StartsWith(SharePrefix, StringComparison.OrdinalIgnoreCase))
            s = s[SharePrefix.Length..];
        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(s));
            return JsonSerializer.Deserialize<FarmPreset>(json, Json) is { } p ? Normalize(p) : null;
        }
        catch (Exception e) when (e is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    public static FarmPreset Clone(FarmPreset preset) =>
        Normalize(JsonSerializer.Deserialize<FarmPreset>(JsonSerializer.Serialize(preset, Compact), Json)!);

    private static FarmPreset Normalize(FarmPreset p)
    {
        p.Name ??= "";
        p.Parts ??= [];
        foreach (var part in p.Parts)
        {
            part.Rules ??= [];
            part.Thresholds ??= [];
            part.RawTerms ??= [];
            part.TierMin = Math.Clamp(part.TierMin, 0, 16);
            part.TierMax = Math.Clamp(part.TierMax, 0, 16);
            part.WantCount = Math.Max(1, part.WantCount);
            // Thresholds for properties waystones do not have (early versions offered Magic/Rare Monsters).
            foreach (var kind in part.Thresholds.Keys.Where(k => !FarmMods.PropertyNames.ContainsKey(k)).ToList())
                part.Thresholds.Remove(kind);
        }
        return p;
    }

    public static FarmPart ClonePart(FarmPart part) =>
        JsonSerializer.Deserialize<FarmPart>(JsonSerializer.Serialize(part, Compact), Json)!;
}
