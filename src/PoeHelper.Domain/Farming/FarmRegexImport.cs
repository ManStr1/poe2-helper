using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Farming;

// A preset from someone else's regex: terms are recognized as mods, tiers, property thresholds and tablet type;
// whatever is not recognized stays in RawTerms.
internal sealed class FarmRegexImport(FarmModPool pool, FarmModIndex index)
{
    public FarmPart Import(string search, out List<Phrase> warnings)
    {
        warnings = [];
        var preset = new FarmPart { Item = pool.Item };
        var positive = new List<(SearchTerm Term, List<int> Groups)>();
        var mins = new Dictionary<int, int>();
        FarmRule WantRule(int g) => new(index.Groups[g].Mods[0].Key, FarmRuleMode.Want, mins.TryGetValue(g, out var m) ? m : null);
        foreach (var term in StashSearch.Tokenize(search))
        {
            var raw = StashSearch.Format(term.Pattern, term.Negated);
            if (StashSearch.TryRegex(term.Pattern) is not { } re)
            {
                preset.RawTerms.Add(raw);
                warnings.Add(Phrase.Of(PhraseKey.ImportNotRegex, raw));
                continue;
            }
            if (!term.Negated && TryTier(re, preset) || !term.Negated && TryThreshold(re, preset) || !term.Negated && TryTablet(re, preset))
                continue;

            var groups = new List<int>();
            foreach (var alt in StashSearch.SplitAlternatives(term.Pattern))
            {
                if (StashSearch.TryRegex(alt) is not { } altRe)
                    continue;
                for (var g = 0; g < index.Groups.Count; g++)
                {
                    if (groups.Contains(g))
                        continue;
                    if (index.Groups[g].Mods[0].Templates.Any(t => altRe.IsMatch(FarmRegex.Sample(t))))
                        groups.Add(g);
                    // A threshold term does not match 17 but matches a large number: its minimum is the first match.
                    else if (!term.Negated && index.Groups[g].Mods[0].Templates.FirstOrDefault(t => t.Contains('#') && altRe.IsMatch(t.Replace("#", "999"))) is { } tpl &&
                             Enumerable.Range(0, 1000).FirstOrDefault(v => altRe.IsMatch(tpl.Replace("#", v.ToString())), -1) is var v and > 0)
                    {
                        groups.Add(g);
                        mins[g] = v;
                    }
                }
            }
            if (groups.Count == 0)
            {
                preset.RawTerms.Add(raw);
                warnings.Add(Phrase.Of(PhraseKey.ImportNoMatch, raw));
            }
            else if (term.Negated)
                preset.Rules.AddRange(groups.Select(g => new FarmRule(index.Groups[g].Mods[0].Key, FarmRuleMode.Avoid)));
            else
                positive.Add((term, groups));
        }

        if (positive.Count == 1)
        {
            preset.Want = FarmWant.Any;
            preset.Rules.AddRange(positive[0].Groups.Select(WantRule));
        }
        else if (positive.Count > 1)
        {
            preset.Want = FarmWant.All;
            foreach (var (term, groups) in positive)
            {
                if (groups.Count == 1)
                    preset.Rules.Add(WantRule(groups[0]));
                else
                {
                    var raw = StashSearch.Format(term.Pattern);
                    preset.RawTerms.Add(raw);
                    warnings.Add(Phrase.Of(PhraseKey.ImportOneOfNotExpressible, raw, groups.Count));
                }
            }
        }
        return preset;
    }

    private bool TryTier(Regex re, FarmPart preset)
    {
        if (pool.Item != FarmItemKind.Waystone)
            return false;
        var tiers = Enumerable.Range(1, 16).Where(t => re.IsMatch($"Waystone (Tier {t})")).ToList();
        if (tiers.Count == 0 || tiers.Count == 16 || index.MatchesAnyMod(re))
            return false;
        preset.TierMin = tiers.Min();
        preset.TierMax = tiers.Max();
        return true;
    }

    private bool TryThreshold(Regex re, FarmPart preset)
    {
        if (pool.Item != FarmItemKind.Waystone || index.MatchesAnyMod(re))
            return false;
        foreach (var (kind, name) in FarmMods.PropertyNames)
        {
            var hit = Enumerable.Range(0, 1000).FirstOrDefault(v => re.IsMatch($"{name}: +{v}% (augmented)"), -1);
            if (hit >= 0)
            {
                preset.Thresholds[kind] = hit;
                return true;
            }
        }
        return false;
    }

    private bool TryTablet(Regex re, FarmPart preset)
    {
        if (pool.Item != FarmItemKind.Tablet || index.MatchesAnyMod(re))
            return false;
        var types = Enum.GetValues<TabletType>().Where(t => re.IsMatch($"{t} Tablet")).ToList();
        if (types.Count != 1)
            return false;
        preset.Tablet = types[0];
        return true;
    }
}
