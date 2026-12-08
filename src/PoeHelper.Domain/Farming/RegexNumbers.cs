namespace PoeHelper.Domain.Farming;

public static class RegexNumbers
{
    // Numbers not below n (up to three digits): 73 -> 7[3-9]|[89]\d|\d{3}.
    public static string AtLeast(int n)
    {
        if (n <= 0)
            return "\\d+";
        var s = n.ToString();
        var alts = new List<string>();
        for (var i = 0; i < s.Length; i++)
        {
            var d = s[i] - '0';
            var rest = s.Length - i - 1;
            if (rest == 0 || s[(i + 1)..].All(c => c == '0'))
            {
                alts.Add(s[..i] + Class(d, 9) + Digits(rest));
                break;
            }
            if (d < 9)
                alts.Add(s[..i] + Class(d + 1, 9) + Digits(rest));
        }
        for (var len = s.Length + 1; len <= 3; len++)
            alts.Add(Digits(len));
        return string.Join("|", alts);
    }

    // Small number ranges for tiers: 5-16 -> [5-9]|1[0-6].
    public static string NumberRange(int a, int b)
    {
        var alts = new List<string>();
        foreach (var g in Enumerable.Range(a, b - a + 1).GroupBy(n => n / 10))
        {
            var prefix = g.Key == 0 ? "" : g.Key.ToString();
            alts.Add(prefix + Class(g.Min() % 10, g.Max() % 10));
        }
        return string.Join("|", alts);
    }

    public static string Grouped(string alternation) => alternation.Contains('|') ? $"({alternation})" : alternation;

    private static string Digits(int count) => count switch { 0 => "", 1 => "\\d", _ => $"\\d{{{count}}}" };

    private static string Class(int from, int to) =>
        from == to ? from.ToString() : from == 0 && to == 9 ? "\\d" : to == from + 1 ? $"[{from}{to}]" : $"[{from}-{to}]";
}
