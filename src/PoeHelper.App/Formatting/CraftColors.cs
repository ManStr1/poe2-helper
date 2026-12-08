using System.Windows.Media;

namespace PoeHelper.App.Formatting;

public static class CraftColors
{
    public static Brush Category(ModCategory category) => category switch
    {
        ModCategory.Elemental => Elemental,
        ModCategory.Fire => Fire,
        ModCategory.Cold => Cold,
        ModCategory.Lightning => Lightning,
        ModCategory.Chaos => Chaos,
        ModCategory.Life => Life,
        ModCategory.Mana => Mana,
        ModCategory.Defences => Defences,
        ModCategory.Attribute => Attribute,
        ModCategory.Offence => Offence,
        _ => Other,
    };

    private static readonly Brush Elemental = Make(0xE3, 0x8B, 0xAE);
    private static readonly Brush Fire = Make(0xEF, 0x7B, 0x54);
    private static readonly Brush Cold = Make(0x6E, 0xC6, 0xF0);
    private static readonly Brush Lightning = Make(0xF2, 0xD0, 0x57);
    private static readonly Brush Chaos = Make(0xB5, 0x7E, 0xDC);
    private static readonly Brush Life = Make(0xE5, 0x58, 0x5E);
    private static readonly Brush Mana = Make(0x5C, 0x8D, 0xF0);
    private static readonly Brush Defences = Make(0x4D, 0xB6, 0xAC);
    private static readonly Brush Attribute = Make(0x9C, 0xCC, 0x65);
    private static readonly Brush Offence = Make(0x9F, 0xA8, 0xDA);
    private static readonly Brush Other = Make(0x9E, 0x9E, 0x9E);

    // Tier badges: best on this ilvl, 1-2 below best, lower or unknown.
    public static readonly Brush BestFill = Make(0x66, 0xBB, 0x6A, 0x38), BestText = Make(0x8B, 0xD1, 0x8E);
    public static readonly Brush NearFill = Make(0xD4, 0xC0, 0x6A, 0x38), NearText = Make(0xE6, 0xD2, 0x80);
    public static readonly Brush LowFill = Make(0xFF, 0xFF, 0xFF, 0x1C), LowText = Make(0xBD, 0xBD, 0xBD);
    public static readonly Brush EssenceFill = Make(0x4D, 0xB6, 0xAC, 0x38), EssenceText = Make(0x80, 0xCB, 0xC4);

    public static readonly Brush OrbsFill = Make(0xD4, 0xC0, 0x6A, 0x24), OrbsText = Make(0xE6, 0xD2, 0x80);
    public static readonly Brush DesecrationFill = Make(0xB5, 0x7E, 0xDC, 0x26), DesecrationText = Make(0xCB, 0xA6, 0xE8);
    public static readonly Brush FracturedFill = Make(0xE5, 0x73, 0x73, 0x2E), FracturedText = Make(0xEF, 0x9A, 0x9A);

    public static readonly Brush DotOpen = Make(0xFF, 0xFF, 0xFF, 0x40), DotLocked = Make(0xFF, 0xFF, 0xFF, 0x14);

    public static readonly Brush LogRemoved = Make(0xEF, 0x8A, 0x8A), LogAdded = Make(0x8B, 0xD1, 0x8E), LogChanged = Make(0xE6, 0xD2, 0x80);

    public static Brush Rarity(string rarity) => rarity switch
    {
        "Rare" => RareName,
        "Magic" => MagicName,
        "Unique" => UniqueName,
        _ => NormalName,
    };

    private static readonly Brush RareName = Make(0xFF, 0xFF, 0x77), MagicName = Make(0x88, 0x88, 0xFF),
        UniqueName = Make(0xAF, 0x60, 0x25), NormalName = Make(0xC8, 0xC8, 0xC8);

    public static readonly Brush RollGood = Make(0x66, 0xBB, 0x6A), RollMid = Make(0xD4, 0xC0, 0x6A), RollLow = Make(0xEF, 0x53, 0x50);

    public static Brush Roll(double quality) => quality >= 0.8 ? RollGood : quality >= 0.4 ? RollMid : RollLow;

    private static SolidColorBrush Make(byte r, byte g, byte b, byte a = 0xFF)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
