using System.Text;
using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Golden;

public class ItemGoldenTests
{
    [Fact]
    public Task Poe2ItemsAreParsedAnalyzedAndPriced()
    {
        var query = new PriceQuery(TestData.Poe2Prices);
        var pages = TestData.ModPoolPages().ToHashSet();
        var text = new StringBuilder();
        foreach (var (name, itemText) in TestData.Items("poe2"))
        {
            text.AppendLine($"## {name}");
            AppendClipboard(text, itemText, query);
            if (CraftItem.Parse(itemText) is not { } item)
            {
                text.AppendLine("craft: not an affix item");
                continue;
            }
            var page = ModPages.For(item);
            text.AppendLine($"craft page: {page?.Id ?? "none"}");
            if (page != null && pages.Contains(page.Id))
                text.Append(Describe.Analysis(CraftAnalysis.Create(item, TestData.ModPool(page.Id))));
        }
        return Verify(text.ToString());
    }

    [Fact]
    public Task Poe1ItemsAreParsed()
    {
        var text = new StringBuilder();
        foreach (var (name, itemText) in TestData.Items("poe1"))
        {
            text.AppendLine($"## {name}");
            text.AppendLine(Clipboard(ClipboardItem.Parse(itemText)));
        }
        return Verify(text.ToString());
    }

    private static void AppendClipboard(StringBuilder text, string itemText, PriceQuery query)
    {
        var clip = ClipboardItem.Parse(itemText);
        text.AppendLine(Clipboard(clip));
        var active = query.Active(clip);
        var (main, detail) = query.Describe(active);
        text.AppendLine($"active: {query.Format(active)} | main «{main}» detail «{detail}»");
        var passive = query.Passive(clip.Rarity, clip.Header);
        text.AppendLine($"passive: {query.Format(passive)}");
    }

    private static string Clipboard(ClipboardItem c) =>
        $"clipboard: {c.ItemClass} | {c.Rarity} | {string.Join(" / ", c.Header)} | unid {c.Unidentified} corrupted {c.Corrupted} " +
        $"level {c.GemLevel?.ToString() ?? "-"} quality {c.Quality} stack {c.StackSize} links {c.Links} tier {c.GemTier?.ToString() ?? "-"} spirit {c.SpiritGem}";
}
