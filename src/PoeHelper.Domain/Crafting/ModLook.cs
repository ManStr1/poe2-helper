using System.Globalization;
using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Crafting;

public enum ModCategory { Elemental, Fire, Cold, Lightning, Chaos, Life, Mana, Defences, Attribute, Offence, Other }

public enum ModTextPart { Plain, Value, Range }

// Mod display: a category from tags (poe2db "energy_shield", Ctrl+Alt+C "Energy Shield"), value and range parts, roll quality.
public static partial class ModLook
{
    // Order matters: fire resistance is tagged elemental, fire and resistance and must count as fire.
    private static readonly (ModCategory Category, string[] Tags)[] Rules =
    [
        (ModCategory.Elemental, ["all_elemental"]),
        (ModCategory.Fire, ["fire"]),
        (ModCategory.Cold, ["cold"]),
        (ModCategory.Lightning, ["lightning"]),
        (ModCategory.Chaos, ["chaos"]),
        (ModCategory.Life, ["life", "flat_life_regen"]),
        (ModCategory.Mana, ["mana"]),
        (ModCategory.Defences, ["defences", "evasion", "armour", "energy_shield"]),
        (ModCategory.Attribute, ["attribute"]),
        (ModCategory.Offence, ["damage", "attack", "caster", "physical", "critical", "speed", "minion", "ailment", "bleed", "poison"]),
    ];

    // Mods without tags (essence, crafted) fall back to words of the text, in the same order.
    private static readonly (ModCategory Category, string[] Words)[] TextRules =
    [
        (ModCategory.Elemental, ["elemental"]),
        (ModCategory.Fire, ["fire"]),
        (ModCategory.Cold, ["cold"]),
        (ModCategory.Lightning, ["lightning"]),
        (ModCategory.Chaos, ["chaos"]),
        (ModCategory.Life, ["life"]),
        (ModCategory.Mana, ["mana"]),
        (ModCategory.Defences, ["energy shield", "evasion", "armour"]),
        (ModCategory.Attribute, ["strength", "dexterity", "intelligence", "attributes"]),
        (ModCategory.Offence, ["damage", "attack", "spell", "critical", "speed"]),
    ];

    public static ModCategory Category(IEnumerable<string> tags, IEnumerable<string>? lines = null)
    {
        var set = tags.Select(t => t.Trim().ToLowerInvariant().Replace(' ', '_')).ToHashSet();
        // All-resistance carries the fire, cold and lightning tags at once.
        if (set.Contains("fire") && set.Contains("cold") && set.Contains("lightning"))
            set.Add("all_elemental");
        foreach (var (category, names) in Rules)
            if (names.Any(set.Contains))
                return category;
        if (lines != null)
        {
            var text = string.Join(" ", lines).ToLowerInvariant();
            foreach (var (category, words) in TextRules)
                if (words.Any(text.Contains))
                    return category;
        }
        return ModCategory.Other;
    }

    [GeneratedRegex(@"(?<v>-?\d+(?:\.\d+)?)\((?<a>-?\d+(?:\.\d+)?)-(?<b>-?\d+(?:\.\d+)?)\)")]
    private static partial Regex RolledValue();

    public static IReadOnlyList<(string Text, ModTextPart Part)> Split(string line)
    {
        var parts = new List<(string, ModTextPart)>();
        var pos = 0;
        foreach (Match m in RolledValue().Matches(line))
        {
            var start = m.Index;
            if (start > 0 && line[start - 1] == '+')
                start--;
            if (start > pos)
                parts.Add((line[pos..start], ModTextPart.Plain));
            var range = m.Groups["v"].Index + m.Groups["v"].Length;
            parts.Add((line[start..range], ModTextPart.Value));
            parts.Add((line[range..(m.Index + m.Length)], ModTextPart.Range));
            pos = m.Index + m.Length;
        }
        if (pos < line.Length)
            parts.Add((line[pos..], ModTextPart.Plain));
        return parts;
    }

    // 0..1: where the rolled values sit within the tier ranges; null without ranges.
    public static double? RollQuality(IEnumerable<string> lines)
    {
        var qualities = new List<double>();
        foreach (var line in lines)
            foreach (Match m in RolledValue().Matches(line))
            {
                var v = Num(m.Groups["v"].Value);
                var a = Num(m.Groups["a"].Value);
                var b = Num(m.Groups["b"].Value);
                if (Math.Abs(b - a) < 1e-9)
                    continue;
                qualities.Add(Math.Clamp((v - a) / (b - a), 0, 1));
            }
        return qualities.Count > 0 ? qualities.Average() : null;
    }

    private static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
