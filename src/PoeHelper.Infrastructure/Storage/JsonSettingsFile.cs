using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace PoeHelper.Infrastructure.Storage;

// settings.json shared by several owners: every save merges its own keys and keeps the rest.
public sealed class JsonSettingsFile(string path, ILogger<JsonSettingsFile> log)
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public JsonObject? Read()
    {
        try
        {
            return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) as JsonObject : null;
        }
        catch (Exception e)
        {
            log.LogError(e, "settings.json could not be read");
            return null;
        }
    }

    public void Merge(Action<JsonObject> change)
    {
        try
        {
            var json = File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject existing ? existing : new JsonObject();
            change(json);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json.ToJsonString(Indented));
        }
        catch (Exception e)
        {
            log.LogError(e, "settings.json could not be saved");
        }
    }
}
