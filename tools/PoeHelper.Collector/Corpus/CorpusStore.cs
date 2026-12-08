using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace PoeHelper.Collector.Corpus;

internal sealed class CorpusStore
{
    public const string RejectedDir = "_rejected";
    public const string NoAltSuffix = "_noalt";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private static readonly UTF8Encoding Utf8 = new(false);

    private readonly List<SampleMeta> _samples = [];

    public CorpusStore(string root)
    {
        Root = Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
        foreach (var path in Directory.EnumerateFiles(Root, "*.json", SearchOption.AllDirectories))
        {
            if (!IsRejected(path) && TryLoad(path) is { } meta)
                _samples.Add(meta);
        }
    }

    public string Root { get; }
    public IReadOnlyList<SampleMeta> Samples => _samples;

    public static string DefaultRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PoeHelper.sln")))
                return Path.Combine(dir.FullName, "corpus");
        }
        return Path.Combine(AppContext.BaseDirectory, "corpus");
    }

    public async Task<string> SaveAsync(SampleMeta meta, CapturedFrame frame, CapturedFrame? noAltFrame, string? text, string category)
    {
        var dir = Path.Combine(Root, meta.Game, category);
        Directory.CreateDirectory(dir);
        var tag = string.IsNullOrEmpty(meta.Tag) ? "" : "_" + meta.Tag;
        meta.Id = $"{meta.Game}_{category}{tag}_{meta.CapturedAtUtc.ToLocalTime():yyyyMMdd_HHmmss_fff}";
        var basePath = Path.Combine(dir, meta.Id);

        var sw = Stopwatch.StartNew();
        await frame.SavePngAsync(basePath + ".png");
        meta.PngSaveMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);
        if (noAltFrame != null)
            await noAltFrame.SavePngAsync(basePath + NoAltSuffix + ".png");

        if (text != null)
            await File.WriteAllTextAsync(basePath + ".txt", text, Utf8);
        await File.WriteAllTextAsync(basePath + ".json", JsonSerializer.Serialize(meta, JsonOptions), Utf8);

        meta.BasePath = basePath;
        _samples.Add(meta);
        return basePath + ".png";
    }

    public void Reject(SampleMeta meta)
    {
        if (meta.BasePath == null)
            return;

        var dir = Path.GetDirectoryName(meta.BasePath)!;
        var name = Path.GetFileName(meta.BasePath);
        var targetDir = Path.Combine(Root, RejectedDir, Path.GetRelativePath(Root, dir));
        Directory.CreateDirectory(targetDir);
        foreach (var suffix in new[] { ".png", NoAltSuffix + ".png", ".txt", ".json" })
        {
            var file = Path.Combine(dir, name + suffix);
            if (File.Exists(file))
                File.Move(file, Path.Combine(targetDir, name + suffix));
        }
        _samples.Remove(meta);
    }

    private bool IsRejected(string path) =>
        Path.GetRelativePath(Root, path).StartsWith(RejectedDir + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static SampleMeta? TryLoad(string path)
    {
        try
        {
            var meta = JsonSerializer.Deserialize<SampleMeta>(File.ReadAllText(path), JsonOptions);
            if (meta != null)
                meta.BasePath = path[..^".json".Length];
            return meta;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
