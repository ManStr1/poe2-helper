using System.Text.Json;
using PoeHelper.Tests.Support;
using Xunit.Abstractions;

namespace PoeHelper.Tests.Recognition;

[Trait("Category", "Corpus")]
public class CorpusRecognitionTests(ITestOutputHelper output)
{
    [CorpusFact]
    public async Task HoverRecognitionGivesSameAnswerAsClipboardText()
    {
        var query = new PriceQuery(TestData.Poe2Prices);
        var reader = new TooltipReader(HeaderOcr.TryCreate("en-US")!);
        int total = 0, ok = 0;
        foreach (var sample in Samples())
        {
            var expected = Expected(sample, query);
            if (expected == null)
                continue;
            foreach (var frame in Frames(sample.BasePath))
            {
                var image = await BgraImage.LoadAsync(frame);
                using var bitmap = image.ToSoftwareBitmap();
                var header = await reader.ReadAsync(bitmap, sample.CursorX, sample.CursorY, new ReadTimings());
                var actual = header == null ? "no header" : query.Format(query.Passive(header.Rarity, header.Lines));
                total++;
                if (actual == expected)
                    ok++;
                else
                    output.WriteLine($"{Path.GetFileName(frame)}: {actual} (expected {expected})");
            }
        }

        Assert.True(total > 0);
        Assert.True(ok >= total * 0.97, $"{ok}/{total} frames recognized");
    }

    private static string? Expected(CorpusSample sample, PriceQuery query)
    {
        if (File.Exists(sample.BasePath + ".txt"))
        {
            var item = ClipboardItem.Parse(File.ReadAllText(sample.BasePath + ".txt"));
            return query.Format(query.Passive(item.Rarity == "Divination Card" ? "Currency" : item.Rarity, item.Header));
        }
        return sample.Rarity != null && sample.Header.Length > 0 ? query.Format(query.Passive(sample.Rarity, sample.Header)) : null;
    }

    private static IEnumerable<string> Frames(string basePath)
    {
        yield return basePath + ".png";
        if (File.Exists(basePath + "_noalt.png"))
            yield return basePath + "_noalt.png";
    }

    private static IEnumerable<CorpusSample> Samples() =>
        Directory.EnumerateFiles(Path.Combine(CorpusFactAttribute.Directory, "poe2"), "*.json", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(CorpusSample.Load)
            .Where(s => s.Kind == "item" && File.Exists(s.BasePath + ".png"));

    private sealed record CorpusSample(string Kind, string? Rarity, string[] Header, int CursorX, int CursorY, string BasePath)
    {
        public static CorpusSample Load(string jsonPath)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
            var root = doc.RootElement;
            string? Text(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            var header = root.TryGetProperty("header", out var h) ? h.EnumerateArray().Select(e => e.GetString() ?? "").ToArray() : [];
            return new CorpusSample(Text("kind") ?? "item", Text("rarity"), header,
                root.GetProperty("cursorX").GetInt32(), root.GetProperty("cursorY").GetInt32(), jsonPath[..^".json".Length]);
        }
    }
}
