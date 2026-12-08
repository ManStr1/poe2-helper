using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Crafting;

// Word-by-word search in any order ("life max" finds "+# to maximum Life"). A query word matches a mod word if it is
// contained in it, is a subsequence starting with the same letter (3+ letters: "dmg", "phys") or the initials of
// consecutive words (2+ letters: "es", "ms"). Queries typed in the Russian keyboard layout are found too.
public sealed partial class ModSearch
{
    private readonly string[][] _variants;

    public ModSearch(string? query)
    {
        var tokens = Words(query);
        var latin = Words(FromRussianLayout(query ?? ""));
        _variants = tokens.Length == 0 ? [] :
            latin.SequenceEqual(tokens) ? [tokens] : [tokens, latin];
    }

    public bool IsEmpty => _variants.Length == 0;

    public bool Matches(params string?[] fields)
    {
        if (IsEmpty)
            return true;
        var words = fields.Select(Words).ToList();
        return _variants.Any(tokens => tokens.All(t => words.Any(w => TokenMatches(w, t))));
    }

    private static bool TokenMatches(string[] words, string token)
    {
        foreach (var w in words)
            if (w.Contains(token, StringComparison.Ordinal) ||
                token.Length >= 3 && w[0] == token[0] && IsSubsequence(token, w))
                return true;
        // Initials of consecutive words.
        if (token.Length >= 2 && token.All(char.IsLetter))
            for (int i = 0; i + token.Length <= words.Length; i++)
            {
                int k = 0;
                while (k < token.Length && words[i + k][0] == token[k])
                    k++;
                if (k == token.Length)
                    return true;
            }
        return false;
    }

    private static bool IsSubsequence(string token, string word)
    {
        int j = 0;
        foreach (var c in word)
            if (j < token.Length && c == token[j])
                j++;
        return j == token.Length;
    }

    private static string[] Words(string? s) =>
        string.IsNullOrWhiteSpace(s) ? [] :
        NonWord().Split(s.ToLowerInvariant()).Where(w => w.Length > 0).ToArray();

    private const string RuKeyboardLayout = "йцукенгшщзхъфывапролджэячсмитьбю";
    private const string EnKeyboardLayout = "qwertyuiop[]asdfghjkl;'zxcvbnm,.";

    private static string FromRussianLayout(string s) =>
        new(s.ToLowerInvariant().Select(c => RuKeyboardLayout.IndexOf(c) is var i and >= 0 ? EnKeyboardLayout[i] : c).ToArray());

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}
