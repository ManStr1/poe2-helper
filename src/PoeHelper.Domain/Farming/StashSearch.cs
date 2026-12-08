using System.Text;
using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Farming;

// Stash search as in the game: space-separated terms must all match, quotes keep spaces, a leading "!" negates,
// each term is a case-insensitive regex.
public static class StashSearch
{
    public static IReadOnlyList<SearchTerm> Tokenize(string search)
    {
        var terms = new List<SearchTerm>();
        var sb = new StringBuilder();
        var quoted = false;
        void Flush()
        {
            if (sb.Length == 0)
                return;
            var s = sb.ToString();
            terms.Add(s.StartsWith('!') ? new SearchTerm(s[1..], true) : new SearchTerm(s, false));
            sb.Clear();
        }
        foreach (var ch in search)
        {
            if (ch == '"')
                quoted = !quoted;
            else if (ch == ' ' && !quoted)
                Flush();
            else
                sb.Append(ch);
        }
        Flush();
        return terms;
    }

    public static string Format(string pattern, bool negated = false)
    {
        var body = (negated ? "!" : "") + pattern;
        return pattern.Contains(' ') ? $"\"{body}\"" : body;
    }

    public static bool IsMatch(string search, string itemText) =>
        Tokenize(search).All(t => TryRegex(t.Pattern) is { } re && re.IsMatch(itemText) != t.Negated);

    public static Regex? TryRegex(string pattern)
    {
        try
        {
            return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static IReadOnlyList<string> SplitAlternatives(string pattern)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (var i = 0; i < pattern.Length; i++)
        {
            switch (pattern[i])
            {
                case '\\': i++; break;
                case '(' or '[': depth++; break;
                case ')' or ']': depth--; break;
                case '|' when depth == 0:
                    parts.Add(pattern[start..i]);
                    start = i + 1;
                    break;
            }
        }
        parts.Add(pattern[start..]);
        return parts;
    }
}
