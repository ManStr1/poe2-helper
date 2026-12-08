namespace PoeHelper.Domain.Pricing;

// Parses only what poe.ninja pricing needs. GemTier and SpiritGem are for PoE 2 gems: a support gem tier
// ("Tier: 5" is Uncut Support Gem (Level 5)) and a persistent spirit gem (cut from an Uncut Spirit Gem).
public sealed record ClipboardItem(
    string ItemClass, string Rarity, string[] Header, bool Unidentified, bool Corrupted,
    int? GemLevel, int Quality, int StackSize, int Links, int? GemTier = null, bool SpiritGem = false)
{
    private const string Separator = "--------";

    public static ClipboardItem Parse(string text)
    {
        var lines = text.Replace("\r", "").Split('\n').Select(l => l.TrimEnd()).ToArray();
        var sections = new List<List<string>> { new() };
        foreach (var line in lines)
        {
            if (line == Separator)
                sections.Add([]);
            else if (line.Length > 0)
                sections[^1].Add(line);
        }

        var head = sections[0];
        string Field(string prefix) => head.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..] ?? "";
        var rarity = Field("Rarity: ");

        // The name normally follows Rarity; for an item the character cannot use, PoE 2 puts a warning there
        // and moves the name to the next section.
        var headerSection = 0;
        var header = HeaderLines(head);
        while (header.Length == 0 && headerSection + 1 < sections.Count)
            header = HeaderLines(sections[++headerSection]);

        int? gemLevel = null, gemTier = null;
        var spirit = false;
        if (rarity == "Gem" && sections.Count > headerSection + 1)
        {
            // Gem level and tier are in the properties block; "Level:" under requirements is the character level.
            var props = sections[headerSection + 1];
            string? Prop(string prefix) => props.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
            if (Prop("Level: ") is { } level)
                gemLevel = LeadingInt(level);
            if (Prop("Tier: ") is { } tier)
                gemTier = LeadingInt(tier);
            spirit = props.Any(l => l.Split(',').Any(t => t.Trim() == "Persistent")) ||
                     Prop("Reservation: ")?.Contains("Spirit", StringComparison.Ordinal) == true;
        }

        var quality = 0;
        var stack = 1;
        var links = 0;
        foreach (var line in lines)
        {
            if (line.StartsWith("Quality: ", StringComparison.Ordinal))
                quality = LeadingInt(line["Quality: ".Length..]) ?? 0;
            else if (line.StartsWith("Stack Size: ", StringComparison.Ordinal))
                stack = LeadingInt(line["Stack Size: ".Length..].Split('/')[0]) ?? 1;
            else if (line.StartsWith("Sockets: ", StringComparison.Ordinal))
                links = line["Sockets: ".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(g => g.Count(c => c == '-') + 1).DefaultIfEmpty(0).Max();
        }

        return new ClipboardItem(Field("Item Class: "), rarity, header,
            lines.Contains("Unidentified"), lines.Contains("Corrupted"), gemLevel, quality, stack, links, gemTier, spirit);
    }

    private static string[] HeaderLines(List<string> section) => section
        .Where(l => !l.StartsWith("Item Class: ", StringComparison.Ordinal) && !l.StartsWith("Rarity: ", StringComparison.Ordinal)
                    && !l.StartsWith("You cannot use this item", StringComparison.Ordinal))
        .ToArray();

    // Thousands separators (space, no-break space, comma) are skipped.
    private static int? LeadingInt(string s)
    {
        var digits = new string(s.TrimStart('+', ' ').TakeWhile(c => char.IsDigit(c) || c is ' ' or ' ' or ',')
            .Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var v) ? v : null;
    }
}
