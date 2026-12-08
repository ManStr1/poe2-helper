using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Crafting;

public enum SourceKind { Orbs, Desecration, Essence }

public sealed record SourceOption(SourceKind Kind, Phrase Label, string Currency, Phrase Detail);

public sealed record SourceGroup(int Order, string Label)
{
    public override string ToString() => Label;
}

// A normal mod comes from orbs and, if the class has a bone, from desecration (revealed from the normal pool),
// plus essences with the same text. Lord mods (Amanamu, Kurgal, Ulaman) come from bones only.
public static partial class AffixSources
{
    [GeneratedRegex(@"^(?:Lesser|Greater|Perfect) ")]
    private static partial Regex EssenceGrade();

    [GeneratedRegex(@"(?:_(?:str|dex|int))+$")]
    private static partial Regex AttributeSuffix();

    // "Body_Armours_dex" -> "Body Armours".
    public static string ItemClassOf(string pageId) => AttributeSuffix().Replace(pageId, "").Replace('_', ' ');

    // "Greater Essence of the Body" -> "Essence of the Body".
    public static string EssenceFamily(string name) => EssenceGrade().Replace(name, "");

    public static SourceOption Orbs() =>
        new(SourceKind.Orbs, Phrase.Of(PhraseKey.SourceOrbs), "Exalted Orb", Phrase.Of(PhraseKey.SourceOrbsDetail));

    public static SourceOption? Bone(string pageId, string? lord = null)
    {
        if (CraftCurrencies.Bone(ItemClassOf(pageId)) is not { } bone)
            return null;
        return lord == null
            ? new SourceOption(SourceKind.Desecration, Phrase.Of(PhraseKey.SourceDesecration), $"Preserved {bone}",
                Phrase.Of(PhraseKey.SourceBoneDetail, bone))
            : new SourceOption(SourceKind.Desecration, Phrase.Of(PhraseKey.SourceLordDesecration, lord), $"Preserved {bone}",
                Phrase.Of(PhraseKey.SourceLordBoneDetail, bone, lord));
    }

    public static IEnumerable<SourceOption> Essences(IEnumerable<AffixMod> essenceMods) =>
        essenceMods.GroupBy(m => EssenceFamily(m.Name))
            .Select(g =>
            {
                var grades = g.OrderBy(m => m.Level).ToList();
                var icon = grades.FirstOrDefault(m => m.Name == g.Key)?.Name ?? grades[0].Name;
                var detail = Phrase.Lines([EssenceAction(grades[0].PerfectEssence),
                    .. grades.Select(m => Phrase.Of(PhraseKey.EssenceGrade, m.Name, m.Level, m.Text))]);
                return new SourceOption(SourceKind.Essence, g.Key, icon, detail);
            });

    public static Phrase EssenceAction(bool perfect) =>
        Phrase.Of(perfect ? PhraseKey.PerfectEssenceAction : PhraseKey.EssenceAction);

    // Catalog sections use poe2db's names: craftable ones first, then special sections (Breach...), then non-affix ones.
    public static SourceGroup Category(string key) => key switch
    {
        "normal" => new(0, "Base"),
        "desecrated" => new(1, "Desecrated Modifiers"),
        "essence" => new(2, "Essence"),
        "perfect_essence" => new(3, "Perfect Essence / Alloy"),
        "breach_otherworldly" => new(10, "Otherworldly"),
        "breach_minion" => new(11, "The Genesis Tree Minion"),
        "breach_caster" => new(12, "The Genesis Tree Caster"),
        "liquid" => new(13, "Liquid Emotions"),
        "soul" => new(20, "Medved's Tending"),
        "destruction" => new(21, "Thrud's Might"),
        "berserking" => new(22, "Vorana's Carnage"),
        "chronomancy" => new(23, "Uhtred's Sidereus"),
        "marksman" => new(24, "Kolr's Hunt"),
        "decay" => new(25, "Katla's Gloom"),
        "rotmother" => new(26, "Rotmother's Ducat"),
        "corrupted" => new(40, "Corrupted"),
        "corruption_upgrade" => new(41, "Orb of Sacrifice"),
        "socketable" => new(42, "Augment"),
        "bonded" => new(43, "Bonded Modifiers"),
        "enchant" => new(44, "Enchant"),
        _ => new(50, key),
    };

    // The lord of a desecrated mod, from poe2db tags (amanamu_mod...).
    public static string? Lord(AffixMod mod) =>
        mod.Tags.FirstOrDefault(t => t.EndsWith("_mod", StringComparison.Ordinal) && t != "unveiled_mod") is { } tag
            ? char.ToUpperInvariant(tag[0]) + tag[1..^4]
            : null;
}
