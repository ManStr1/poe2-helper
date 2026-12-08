using System.Text;

namespace PoeHelper.Domain.Common;

public static class TextCompare
{
    // The game renders headers in small caps: compare upper case letters, digits, apostrophes, hyphens and commas only.
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var raw in text.ToUpperInvariant())
        {
            var c = raw is '’' or '‘' or '`' or '´' ? '\'' : raw;
            if (char.IsLetterOrDigit(c) || c is '\'' or '-' or ',')
                sb.Append(c);
            else if (char.IsWhiteSpace(c) && sb.Length > 0 && sb[^1] != ' ')
                sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    public static string Join(IEnumerable<string> lines) =>
        string.Join(" | ", lines.Select(Normalize).Where(l => l.Length > 0));

    // Character error rate: Levenshtein distance divided by the expected length.
    public static double Cer(string expected, string actual)
    {
        if (expected.Length == 0)
            return actual.Length == 0 ? 0 : 1;
        return Math.Min(1.0, Levenshtein(expected, actual) / (double)expected.Length);
    }

    public static int Levenshtein(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
            prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }
}
