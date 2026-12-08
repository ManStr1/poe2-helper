namespace PoeHelper.App.Formatting;

internal static class HoverStatusText
{
    public static string Format(HoverStatus status) => status switch
    {
        HoverStatus.Disabled => Strings.Hover_Disabled,
        HoverStatus.NoGame => Strings.Hover_GameNotInFront,
        HoverStatus.CursorOutside => Strings.Hover_CursorOutside,
        HoverStatus.NoHeader => Strings.Hover_NoHeader,
        HoverStatus.NoPrices => Strings.Hover_PricesNotLoaded,
        _ => "",
    };
}
