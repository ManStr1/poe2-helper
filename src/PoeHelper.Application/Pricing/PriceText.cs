namespace PoeHelper.Application.Pricing;

public static class PriceText
{
    public static string Format(this PriceQuery query, PriceAnswer a) => a.Kind switch
    {
        "Price" => T("Price_PriceLine", a.Name.Text(), query.Money(a.Value!.Value), NoteSuffix(a), Marks(a)),
        "Range" => T("Price_RangeLine", a.Name.Text(), query.Money(a.Min!.Value), query.Money(a.Max!.Value), query.Money(a.Value!.Value),
            NoteSuffix(a), Marks(a)),
        "NotFound" => T("Price_NotInDictionary", a.Name.Text()),
        _ => a.Note?.Text() ?? "",
    };

    public static (string Main, string Detail) Describe(this PriceQuery query, PriceAnswer a) => a.Kind switch
    {
        "Price" => (query.Money(a.Value!.Value), a.Name.Text() + NoteSuffix(a)),
        "Range" => ($"{query.Money(a.Min!.Value)} – {query.Money(a.Max!.Value)}", RangeDetail(query, a)),
        "NotFound" => ("?", T("Price_NotInDictionary", a.Name.Text())),
        _ => ("", a.Note?.Text() ?? ""),
    };

    public static PriceView View(this PriceQuery query, PriceAnswer a) => a.Kind switch
    {
        "Price" => new PriceView([query.MoneyParts(a.Value!.Value)], a.Name.Text() + NoteSuffix(a), query.Tier(a.Value.Value))
        { Trend = PriceQuery.ShownTrend(a), LowData = a.LowData },
        "Range" => new PriceView([query.MoneyParts(a.Min!.Value), query.MoneyParts(a.Max!.Value)], RangeDetail(query, a),
            query.Tier(a.Value!.Value))
        { Trend = PriceQuery.ShownTrend(a), LowData = a.LowData },
        "NotFound" => new PriceView([], T("Price_NotOnNinja", a.Name.Text()), PriceTier.None),
        _ => new PriceView([], a.Note?.Text() ?? "", PriceTier.None),
    };

    private static string RangeDetail(PriceQuery query, PriceAnswer a) =>
        T("Price_RangeDetail", a.Name.Text(), query.Money(a.Value!.Value), NoteSuffix(a));

    private static string NoteSuffix(PriceAnswer a) => a.Note is { } note ? T("Price_NoteSuffix", note.Text()) : "";

    private static string Marks(PriceAnswer a) =>
        (a.LowData ? PhraseText.Template("Price_LowDataMark") : "") +
        (PriceQuery.ShownTrend(a) is { } t ? T("Price_TrendMark", t > 0 ? "▲" : "▼", Math.Abs(t)) : "");

    private static string T(string template, params object[] args) => PhraseText.Format(PhraseText.Template(template), args);
}
