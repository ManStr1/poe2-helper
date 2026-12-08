using System.Reflection;
using System.Text.Json.Nodes;
using PoeHelper.Infrastructure.Http;

namespace PoeHelper.Infrastructure.Zones;

public static class ZoneGuideData
{
    private const string ResourcePrefix = "PoeHelper.Infrastructure.Zones.";

    private static readonly HttpClient Http = HttpClients.Create(TimeSpan.FromSeconds(20));
    private static readonly SemaphoreSlim Downloads = new(2);

    public static string LicenseText()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourcePrefix + "zone-guide.LICENSE.txt");
        return stream == null ? "" : new StreamReader(stream).ReadToEnd().Trim();
    }

    public static ZoneGuide Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourcePrefix + "zone-guide.json")
                           ?? throw new InvalidOperationException("zone-guide.json is not embedded");
        return Parse(JsonNode.Parse(stream)!.AsObject());
    }

    public static ZoneGuide Parse(JsonObject json)
    {
        var zones = json["zones"]!.AsObject().Select(pair =>
        {
            var (code, node) = (pair.Key, pair.Value!.AsObject());
            return new ZoneInfo(code, (string?)node["act"] ?? "", (string?)node["name"] ?? code, (string?)node["notes"] ?? "",
                node["images"]?.AsArray().Select(i => (string)i!).ToList() ?? [], (string?)node["layout"]);
        });
        return new ZoneGuide(zones, (string)json["source"]!, (string)json["license"]!, (string)json["imageBase"]!);
    }

    public static async Task<string?> ImageAsync(this ZoneGuide guide, string image, string cacheDir, CancellationToken token = default)
    {
        var file = Path.Combine(cacheDir, string.Concat(image.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == ' ' ? '_' : c)));
        if (File.Exists(file))
            return file;
        await Downloads.WaitAsync(token);
        try
        {
            if (File.Exists(file))
                return file;
            var url = guide.ImageBase + string.Join("/", image.Split('/').Select(Uri.EscapeDataString));
            var bytes = await Http.GetByteArrayAsync(url, token);
            Directory.CreateDirectory(cacheDir);
            var tmp = file + ".tmp";
            await File.WriteAllBytesAsync(tmp, bytes, token);
            File.Move(tmp, file, overwrite: true);
            return file;
        }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            Downloads.Release();
        }
    }
}
