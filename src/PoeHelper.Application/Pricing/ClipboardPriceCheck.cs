namespace PoeHelper.Application.Pricing;

public enum CopiedNote { NotPriced, InCraft, InCraftNeedsAdvancedCopy, PricesLoading }

public abstract record ClipboardCheck;

public sealed record FarmItemCopied(FarmItemKind Kind) : ClipboardCheck;

public sealed record CopiedWithoutPrice(string Name, CopiedNote Note) : ClipboardCheck;

public sealed record CopiedPriced(string Title, string Rarity, PriceAnswer Answer, PriceQuery Query) : ClipboardCheck;

// Ctrl+Alt+C in the game: waystones and tablets go to the farm check, rare and lower items are not priced
// (a PoE 2 item may land in the craft tab instead), the rest is priced.
public sealed class ClipboardPriceCheck(PriceCatalog prices)
{
    private const string ItemClassPrefix = "Item Class:";

    public static bool IsItemText(string? text) => text != null && text.StartsWith(ItemClassPrefix, StringComparison.Ordinal);

    public ClipboardCheck Check(string game, string text, bool inCraft)
    {
        if (game == "poe2" && FarmVerdict.KindOf(ItemClassOf(text)) is { } farmKind)
            return new FarmItemCopied(farmKind);
        var item = ClipboardItem.Parse(text);
        var name = string.Join(" ", item.Header);
        if (item.Rarity is "Rare" or "Magic" or "Normal")
            return new CopiedWithoutPrice(name, NoteFor(text, item, inCraft));
        if (prices.Query(game) is not { } query)
            return new CopiedWithoutPrice(name, CopiedNote.PricesLoading);
        return new CopiedPriced(string.Join(" | ", item.Header), item.Rarity, query.Active(item), query);
    }

    private static CopiedNote NoteFor(string text, ClipboardItem item, bool inCraft) =>
        !inCraft ? CopiedNote.NotPriced
        : !CraftItem.HasAdvancedMods(text) && item.Rarity != "Normal" ? CopiedNote.InCraftNeedsAdvancedCopy
        : CopiedNote.InCraft;

    private static string ItemClassOf(string text)
    {
        var end = text.IndexOfAny(['\r', '\n']);
        return (end < 0 ? text : text[..end])[ItemClassPrefix.Length..].Trim();
    }
}
