using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Crafting;

public enum ModPageGroup { Jewellery, Armour, Weapons, Jewels, FlasksAndCharms }

public sealed record ModPage(string Id, Phrase Label, ModPageGroup Group);

public static partial class ModPages
{
    private static readonly string[] AttributeSets = ["str", "dex", "int", "str_dex", "str_int", "dex_int", "str_dex_int"];

    public static IReadOnlyList<ModPage> All { get; } = Build();

    public static ModPage? For(CraftItem item)
    {
        var id = item.ItemClass switch
        {
            "Body Armours" or "Helmets" or "Gloves" or "Boots" or "Shields" => $"{item.ItemClass.Replace(' ', '_')}_{AttributeSuffix(item)}",
            "Jewels" => item.BaseType.Split(' ').LastOrDefault(),
            _ => item.ItemClass.Replace(' ', '_'),
        };
        return All.FirstOrDefault(p => p.Id == id);
    }

    public static string Template(string text) =>
        RepeatedPlaceholder().Replace(Number().Replace(text, "#"), "#");

    public static void AssignTiers(IReadOnlyList<AffixMod> mods)
    {
        foreach (var ladder in mods.GroupBy(m => m.LadderKey))
        {
            var ordered = ladder.OrderByDescending(m => m.Level).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].Tier = i + 1;
                ordered[i].TierCount = ordered.Count;
            }
        }
    }

    private static string AttributeSuffix(CraftItem item)
    {
        var parts = new List<string>();
        if (item.HasArmour) parts.Add("str");
        if (item.HasEvasion) parts.Add("dex");
        if (item.HasEnergyShield) parts.Add("int");
        return parts.Count == 0 ? "str" : string.Join("_", parts);
    }

    private static List<ModPage> Build()
    {
        var pages = new List<ModPage>();
        void Add(ModPageGroup group, params string[] ids) =>
            pages.AddRange(ids.Select(id => new ModPage(id, Phrase.Of(PhraseKey.PageName, id), group)));
        void Armour(string id, params string[] attrs) =>
            pages.AddRange(AttributeSets.Where(attrs.Contains).Select(a => new ModPage($"{id}_{a}",
                Phrase.Of(PhraseKey.ArmourPage, Phrase.Of(PhraseKey.PageName, id), Phrase.Of(PhraseKey.AttributeSet, a)), ModPageGroup.Armour)));

        Add(ModPageGroup.Jewellery, "Amulets", "Rings", "Belts");
        string[] all = ["str", "dex", "int", "str_dex", "str_int", "dex_int"];
        Armour("Body_Armours", [.. all, "str_dex_int"]);
        Armour("Helmets", all);
        Armour("Gloves", all);
        Armour("Boots", all);
        Armour("Shields", "str", "str_dex", "str_int");
        Add(ModPageGroup.Armour, "Bucklers", "Foci", "Quivers");
        Add(ModPageGroup.Weapons, "One_Hand_Maces", "Two_Hand_Maces", "Spears", "Quarterstaves", "Bows", "Crossbows", "Wands",
            "Staves", "Sceptres", "Talismans", "Flails", "Claws", "Daggers", "One_Hand_Swords", "Two_Hand_Swords",
            "One_Hand_Axes", "Two_Hand_Axes", "Traps");
        Add(ModPageGroup.Jewels, "Ruby", "Emerald", "Sapphire", "Diamond");
        Add(ModPageGroup.FlasksAndCharms, "Life_Flasks", "Mana_Flasks", "Charms");
        return pages;
    }

    [GeneratedRegex(@"\((?:[^()]*\d[^()]*)\)|\d+(?:\.\d+)?")]
    private static partial Regex Number();

    [GeneratedRegex("#+")]
    private static partial Regex RepeatedPlaceholder();
}
