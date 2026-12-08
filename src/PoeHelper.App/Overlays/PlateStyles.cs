using System.Windows.Media;

namespace PoeHelper.App.Overlays;

public sealed record PlateStyle(Color Background, double FontSize, Color Amount, Color Border, double BorderThickness,
    Color Detail, double DetailSize, Color Mode)
{
    public bool Light => Background == Colors.White;
}

public static class PlateStyles
{
    public static readonly Color UpOnDark = Color.FromRgb(0x5C, 0xC8, 0x5C), DownOnDark = Color.FromRgb(0xE8, 0x5A, 0x5A);
    public static readonly Color UpOnLight = Color.FromRgb(0x1C, 0x8A, 0x2C), DownOnLight = Color.FromRgb(0xB0, 0x00, 0x00);
    public static readonly Color WarnOnDark = Color.FromRgb(0xE0, 0xA8, 0x40), WarnOnLight = Color.FromRgb(0xA0, 0x60, 0x00);
    public static readonly Color DarkBackground = Color.FromArgb(0xEE, 0x10, 0x10, 0x10);
    public static readonly Color ModeOnDark = Color.FromRgb(0x7A, 0x7A, 0x7A);
    public static readonly Color VerdictOk = Color.FromRgb(0x5C, 0xC8, 0x5C), VerdictBad = Color.FromRgb(0xE8, 0x5A, 0x5A),
        VerdictNone = Color.FromRgb(0x7A, 0x7A, 0x7A), VerdictText = Color.FromRgb(0xD8, 0xD8, 0xD8),
        VerdictMuted = Color.FromRgb(0x8A, 0x8A, 0x8A), VerdictProblem = Color.FromRgb(0xF0, 0xB0, 0x60);

    public static readonly IReadOnlyDictionary<PriceTier, PlateStyle> ByTier = new Dictionary<PriceTier, PlateStyle>
    {
        [PriceTier.None] = new(DarkBackground, 14, Color.FromRgb(0x9A, 0x9A, 0x9A), Color.FromRgb(0x5A, 0x5A, 0x5A), 1,
            Color.FromRgb(0x9A, 0x9A, 0x9A), 13, ModeOnDark),
        [PriceTier.Cheap] = new(DarkBackground, 15, Color.FromRgb(0x9A, 0x9A, 0x9A), Color.FromRgb(0x5A, 0x5A, 0x5A), 1,
            Color.FromRgb(0x8A, 0x8A, 0x8A), 12, ModeOnDark),
        [PriceTier.Normal] = new(DarkBackground, 20, Colors.White, Color.FromRgb(0xC8, 0xAA, 0x6E), 1,
            Color.FromRgb(0xD8, 0xD8, 0xD8), 13, ModeOnDark),
        // Like the top tier of loot filters: white background, red text and border.
        [PriceTier.Valuable] = new(Colors.White, 24, Color.FromRgb(0xE0, 0x00, 0x00), Color.FromRgb(0xFF, 0x00, 0x00), 3,
            Color.FromRgb(0xD0, 0x00, 0x00), 13, Color.FromRgb(0x60, 0x60, 0x60)),
    };
}
