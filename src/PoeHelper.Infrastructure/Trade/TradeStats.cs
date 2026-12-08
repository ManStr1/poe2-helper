using System.Text.Json;
using System.Text.RegularExpressions;

namespace PoeHelper.Infrastructure.Trade;

// Trade stat ids by template ("#% increased Evasion Rating (Local)"). Mod lines reduce to the same template:
// numbers become "#", the "+" sign is dropped (PoE 2 makes it part of the number).
public sealed class TradeStats
{
    private static readonly Regex Number = new(@"[+-]?\d+(?:\.\d+)?", RegexOptions.Compiled);

    private readonly Dictionary<(string Kind, string Key), (string? Global, string? Local)> _byKey = new();

    public int Count => _byKey.Count;

    public static TradeStats Parse(string json)
    {
        var stats = new TradeStats();
        using var doc = JsonDocument.Parse(json);
        foreach (var group in doc.RootElement.GetProperty("result").EnumerateArray())
        {
            var kind = group.GetProperty("id").GetString()!;
            foreach (var entry in group.GetProperty("entries").EnumerateArray())
            {
                // Option stats ("Allocates #") cannot be matched by text.
                if (entry.TryGetProperty("option", out _))
                    continue;
                var id = entry.GetProperty("id").GetString()!;
                var text = entry.GetProperty("text").GetString()!;
                var local = text.EndsWith(" (Local)", StringComparison.Ordinal);
                var template = local ? text[..^" (Local)".Length] : text;
                var key = (kind, Key(template));
                _ = stats._byKey.TryGetValue(key, out var ids);
                stats._byKey[key] = local ? (ids.Global, ids.Local ?? id) : (ids.Global ?? id, ids.Local);
            }
        }
        return stats;
    }

    // Exact match first, then loose: case-insensitive, Area = Map, singular forms, reduced = increased.
    public string? FindId(string kind, string template)
    {
        var key = Key(template);
        if (_byKey.TryGetValue((kind, key), out var ids) && (ids.Global ?? ids.Local) is { } id)
            return id;
        _loose ??= BuildLoose();
        return _loose.GetValueOrDefault((kind, Loose(key)));
    }

    private Dictionary<(string Kind, string Key), string>? _loose;

    // Built completely before it is published: FindId may run on several threads.
    private Dictionary<(string Kind, string Key), string> BuildLoose()
    {
        var loose = new Dictionary<(string Kind, string Key), string>();
        foreach (var ((k, text), value) in _byKey)
            if ((value.Global ?? value.Local) is { } v)
                loose.TryAdd((k, Loose(text)), v);
        return loose;
    }

    // "Map contains (1-2) additional Essences" and "Map contains an additional Essence" -> "map contain additional essence":
    // no parentheses, numbers or articles, Area = Map, direction words flipped, singular words.
    private static string Loose(string key)
    {
        var text = Regex.Replace(key.ToLowerInvariant(), @"\([^)]*\)", " ")
            .Replace("reduced", "increased").Replace(" less ", " more ").Replace("slower", "faster");
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w is not ("#" or "a" or "an"))
            .Select(w => w == "area" ? "map" : Singular(w));
        return string.Join(' ', words);
    }

    private static string Singular(string w) =>
        w.Length <= 3 ? w :
        w.EndsWith("ies", StringComparison.Ordinal) ? w[..^3] + "y" :
        w.EndsWith("sses", StringComparison.Ordinal) || w.EndsWith("xes", StringComparison.Ordinal) ? w[..^2] :
        w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal) ? w[..^1] : w;

    private static string Key(string text) => Number.Replace(text.Replace("+#", "#"), "#").Trim();
}
