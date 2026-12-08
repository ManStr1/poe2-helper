namespace PoeHelper.App.Formatting;

internal static class PriceStatusText
{
    public static string Format(PriceStatus s)
    {
        var text = s.Kind switch
        {
            PriceStatusKind.Starting => Strings.Prices_Loading,
            PriceStatusKind.SwitchingLeague => Strings.Prices_LoadingShort,
            PriceStatusKind.Unavailable => Strings.Prices_Unavailable,
            PriceStatusKind.FromCache => UiText.Format(Strings.Prices_FromCache, Summary(s)),
            _ => UiText.Format(Strings.Prices_Updated, Summary(s), s.UpdatedAt),
        };
        return s.RefreshFailed ? text + Strings.Prices_RefreshFailed : text;
    }

    private static string Summary(PriceStatus s) => UiText.Format(Strings.Prices_Summary, s.Entries, s.DivineValue, s.SmallSymbol);
}
