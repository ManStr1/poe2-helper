using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Farming;

// A mod is recognized by a short substring of its visible text that no other mod of this item kind and no fixed item
// line contains. Substrings use letters, spaces and plain punctuation only (no digits or regex metacharacters), 3+ chars.
internal sealed class FarmModIndex
{
    public const int MinLength = 3, MaxLength = 32;
    public const string Forbidden = "\"!\\^$.|?*+()[]{}0123456789";
    private const string NumberPattern = @"[+-]?\d+";

    private readonly Dictionary<string, int> _groupOf = [];
    private readonly Dictionary<string, UInt128> _subs = new(StringComparer.Ordinal);
    private readonly HashSet<string> _fixedSubs = new(StringComparer.Ordinal);
    private readonly List<string> _fixedLines;

    public FarmModIndex(FarmModPool pool)
    {
        // Mods with the same text (a tablet mod can be both prefix and suffix) are one group for a regex.
        foreach (var g in pool.Mods.GroupBy(m => m.Key.ToLowerInvariant()))
        {
            if (Groups.Count == 128)
                throw new InvalidOperationException("FarmRegex supports at most 128 distinct mods");
            _groupOf[g.Key] = Groups.Count;
            var lines = g.First().Templates.Select(t => t.ToLowerInvariant()).ToList();
            Groups.Add(new FarmModGroup(g.Key, g.ToList(), lines));
            var bit = UInt128.One << (Groups.Count - 1);
            foreach (var line in lines)
                foreach (var s in Substrings(line))
                    _subs[s] = _subs.GetValueOrDefault(s) | bit;
        }
        _fixedLines = FarmRegex.FixedLines(pool.Item).Select(l => Regex.Replace(l, @"\d+", "#").ToLowerInvariant()).ToList();
        foreach (var line in _fixedLines)
            foreach (var s in Substrings(line))
                _fixedSubs.Add(s);
    }

    public List<FarmModGroup> Groups { get; } = [];

    public int? GroupOf(string key) => _groupOf.TryGetValue(key.ToLowerInvariant(), out var g) ? g : null;

    public UInt128 Mask(IEnumerable<string> keys, List<Phrase> warnings)
    {
        UInt128 mask = 0;
        foreach (var key in keys)
        {
            if (GroupOf(key) is { } g)
                mask |= UInt128.One << g;
            else
                warnings.Add(Phrase.Of(PhraseKey.FarmModMissing, key));
        }
        return mask;
    }

    public static IEnumerable<int> Bits(UInt128 mask)
    {
        for (var i = 0; i < 128; i++)
            if ((mask >> i & 1) != 0)
                yield return i;
    }

    private static int Count(UInt128 mask) => (int)UInt128.PopCount(mask);

    // Substrings that together match every group of the set and nothing else (greedy cover).
    public List<string> Cover(UInt128 set, List<Phrase> warnings)
    {
        var chosen = new List<(string Text, UInt128 Mask)>();
        var uncovered = set;
        while (uncovered != 0)
        {
            (string Text, UInt128 Mask)? best = null;
            double bestScore = 0;
            foreach (var (s, mask) in _subs)
            {
                if ((mask & ~set) != 0 || (mask & uncovered) == 0 || _fixedSubs.Contains(s))
                    continue;
                var score = Count(mask & uncovered) / (double)(Cost(s) + 1);
                if (best == null || score > bestScore ||
                    score == bestScore && (Cost(s) < Cost(best.Value.Text) || Cost(s) == Cost(best.Value.Text) && string.CompareOrdinal(s, best.Value.Text) < 0))
                {
                    best = (s, mask);
                    bestScore = score;
                }
            }
            if (best == null)
                break;
            chosen.Add(best.Value);
            uncovered &= ~best.Value.Mask;
        }

        foreach (var c in chosen.OrderByDescending(c => c.Text.Length).ToList())
        {
            UInt128 others = 0;
            foreach (var o in chosen)
                if (o.Text != c.Text)
                    others |= o.Mask;
            if ((c.Mask & set & ~others) == 0)
                chosen.Remove(c);
        }

        // A mod whose whole text is inside another one: take the substring that hits the fewest other mods.
        foreach (var g in Bits(uncovered))
        {
            var bit = UInt128.One << g;
            var fallback = _subs.Where(p => (p.Value & bit) != 0 && !_fixedSubs.Contains(p.Key))
                .OrderBy(p => Count(p.Value & ~set)).ThenBy(p => Cost(p.Key)).ThenBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => ((string, UInt128)?)(p.Key, p.Value)).FirstOrDefault();
            if (fallback is not { } f)
            {
                warnings.Add(Phrase.Of(PhraseKey.FarmNoSubstring, Groups[g].Mods[0].Text));
                continue;
            }
            chosen.Add(f);
            var extra = Bits(f.Item2 & ~set).Select(i => $"«{Groups[i].Mods[0].Text}»").ToList();
            warnings.Add(Phrase.Of(PhraseKey.FarmInexact, Groups[g].Mods[0].Text, f.Item1, string.Join(", ", extra)));
        }
        return chosen.Select(c => Render(c.Text)).ToList();
    }

    // "Mod with a value of at least min": the shortest substring around the first number that only this mod line has.
    public string? MinTerm(int g, int min)
    {
        var bit = UInt128.One << g;
        foreach (var line in Groups[g].Lines)
        {
            var i = line.IndexOf('#');
            if (i < 0)
                continue;
            for (var len = MinLength; len <= Math.Min(MaxLength, line.Length); len++)
                for (var start = Math.Max(0, i - len + 1); start <= i && start + len <= line.Length; start++)
                {
                    var s = line.Substring(start, len);
                    if (_subs.TryGetValue(s, out var mask) && mask == bit && !_fixedSubs.Contains(s) &&
                        !Groups[g].Lines.Any(l => !ReferenceEquals(l, line) && l.Contains(s)))
                        return Render(s[..(i - start)]) + RegexNumbers.Grouped(RegexNumbers.AtLeast(min)) + Render(s[(i - start + 1)..]);
                }
            // Shared wording: a longer piece from the number to the first difference, checked against all lines.
            var others = Groups.Where((_, k) => k != g).SelectMany(x => x.Lines)
                .Concat(Groups[g].Lines.Where(l => !ReferenceEquals(l, line))).Concat(_fixedLines).ToList();
            for (var end = i + MaxLength + 1; end <= line.Length; end++)
            {
                var s = line[i..end];
                if (s.Any(c => Forbidden.Contains(c)))
                    break;
                if (s[^1] != ' ' && !others.Any(o => o.Contains(s, StringComparison.Ordinal)))
                    return RegexNumbers.Grouped(RegexNumbers.AtLeast(min)) + Render(s[1..]);
            }
            return null;
        }
        return null;
    }

    public string ShortestUnique(string text)
    {
        var others = Groups.SelectMany(g => g.Lines).Concat(_fixedLines.Where(l => l != text)).ToList();
        for (var len = MinLength; len <= text.Length; len++)
            for (var i = 0; i + len <= text.Length; i++)
            {
                var s = text.Substring(i, len);
                if (s.Any(c => Forbidden.Contains(c) || c == '#') || s.StartsWith(' ') || s.EndsWith(' '))
                    continue;
                if (!others.Any(o => o.Contains(s, StringComparison.Ordinal)))
                    return s;
            }
        return text;
    }

    public bool MatchesAnyMod(Regex re) => Groups.Any(g => g.Lines.Any(l => re.IsMatch(FarmRegex.Sample(l))));

    private static IEnumerable<string> Substrings(string line)
    {
        for (var i = 0; i < line.Length; i++)
        {
            var j = i;
            while (j < line.Length && j - i < MaxLength && !Forbidden.Contains(line[j]))
                j++;
            for (var len = MinLength; len <= j - i; len++)
            {
                var s = line.Substring(i, len);
                if (s.Count(char.IsLetter) >= 2 && s[0] != ' ' && s[^1] != ' ')
                    yield return s;
            }
        }
    }

    private static string Render(string sub) => sub.Replace("#", NumberPattern);

    private static int Cost(string sub) => Render(sub).Length;
}

internal sealed record FarmModGroup(string Key, IReadOnlyList<FarmMod> Mods, IReadOnlyList<string> Lines);
