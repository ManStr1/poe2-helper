namespace PoeHelper.Collector.Corpus;

internal sealed record ItemTextInfo(
    string? ItemClass,
    string? Rarity,
    string[] Header,
    bool Unidentified,
    bool Corrupted,
    string[] Influences,
    bool Advanced)
{
    private const string Separator = "--------";
    private const string ItemClassPrefix = "Item Class: ";
    private const string RarityPrefix = "Rarity: ";

    private static readonly HashSet<string> InfluenceLines =
    [
        "Shaper Item",
        "Elder Item",
        "Crusader Item",
        "Hunter Item",
        "Redeemer Item",
        "Warlord Item",
        "Searing Exarch Item",
        "Eater of Worlds Item",
    ];

    public string Slug
    {
        get
        {
            var slug = Rarity is null ? "unknown" : Rarity.ToLowerInvariant().Replace(' ', '-');
            return Unidentified ? slug + "-unid" : slug;
        }
    }

    public static bool LooksLikeItem(string text) => text.StartsWith("Item Class:", StringComparison.Ordinal);

    public static ItemTextInfo Parse(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).ToArray();
        var (itemClass, rarity, header) = ParseHeader(lines);
        return new ItemTextInfo(
            itemClass,
            rarity,
            header,
            lines.Contains("Unidentified"),
            lines.Contains("Corrupted"),
            lines.Where(InfluenceLines.Contains).ToArray(),
            lines.Any(l => l.StartsWith("{ ", StringComparison.Ordinal)));
    }

    private static (string? ItemClass, string? Rarity, string[] Header) ParseHeader(string[] lines)
    {
        string? itemClass = null;
        string? rarity = null;
        var header = new List<string>();
        foreach (var line in lines)
        {
            if (line == Separator)
            {
                // PoE 2 may put "You cannot use this item" in the first section and the name in the next one.
                if (rarity != null && header.Count > 0)
                    break;
                continue;
            }
            if (IsNotice(line))
                continue;

            if (line.StartsWith(ItemClassPrefix, StringComparison.Ordinal))
                itemClass = line[ItemClassPrefix.Length..];
            else if (line.StartsWith(RarityPrefix, StringComparison.Ordinal))
                rarity = line[RarityPrefix.Length..];
            else if (rarity != null && line.Length > 0)
                header.Add(line);
        }
        return (itemClass, rarity, header.ToArray());
    }

    private static bool IsNotice(string line) => line.StartsWith("You cannot use this item", StringComparison.Ordinal);
}
