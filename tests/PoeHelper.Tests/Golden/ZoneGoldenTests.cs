using System.Text;
using System.Text.Json.Nodes;

namespace PoeHelper.Tests.Golden;

public class ZoneGoldenTests
{
    [Fact]
    public Task GuideFindsEveryZoneAndCruelVariants()
    {
        var guide = ZoneGuideData.Load();
        var text = new StringBuilder();
        text.AppendLine($"{guide.Count} zones; {guide.Source}; {guide.License}; {guide.ImageBase}");
        foreach (var code in Codes())
            foreach (var variant in new[] { code, "C_" + code, "C_" + code + "_", code.ToLowerInvariant() })
            {
                var zone = guide.Find(variant);
                text.AppendLine($"{variant}: town {ZoneGuide.IsTown(variant)} => " +
                                (zone == null ? "none" : $"{zone.Code} {zone.Act} «{zone.Name}» layout {zone.Layout ?? "-"} images {string.Join(", ", zone.Images)} notes {zone.Notes.Length}"));
            }
        foreach (var code in new[] { "G1_town", "Hideout_Felled", "MapUberBoss", "" })
            text.AppendLine($"{code}: town {ZoneGuide.IsTown(code)} => {guide.Find(code)?.Code ?? "none"}");
        text.AppendLine($"license text length {ZoneGuideData.LicenseText().ReplaceLineEndings("\n").Length}");
        return Verify(text.ToString());
    }

    [Theory]
    [InlineData("2026/12/05 21:10:02 1234 abc [DEBUG Client 2] Generating level 12 area \"G1_4\" with seed 3829910")]
    [InlineData("2026/12/05 21:10:02 1234 abc [DEBUG Client 2] Generating level 1 area \"G1_town\" with seed 1")]
    [InlineData("2026/12/05 21:10:02 1234 abc [DEBUG Client 2] Generating level 65 area \"MapCrypt\"")]
    [InlineData("2026/12/05 21:10:02 1234 abc [INFO Client 2] : You have entered The Riverbank.")]
    public void ClientLogAreaLines(string line)
    {
        var area = AreaEntered.Parse(line);
        var expected = line switch
        {
            _ when line.Contains("G1_4") => new AreaEntered("G1_4", 12, Seed: 3829910),
            _ when line.Contains("G1_town") => new AreaEntered("G1_town", 1, Seed: 1),
            _ when line.Contains("MapCrypt") => new AreaEntered("MapCrypt", 65),
            _ => null,
        };
        Assert.Equal(expected, area);
    }

    private static List<string> Codes()
    {
        using var stream = typeof(ZoneGuideData).Assembly.GetManifestResourceStream("PoeHelper.Infrastructure.Zones.zone-guide.json")!;
        return JsonNode.Parse(stream)!["zones"]!.AsObject().Select(z => z.Key).ToList();
    }
}
