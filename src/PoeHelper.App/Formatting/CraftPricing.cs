using System.Windows.Media;

namespace PoeHelper.App.Formatting;

// Currency prices and icons of poe.ninja for the craft tab; notes when an icon is still downloading.
public sealed class CraftPricing(PriceCatalog prices, IconCache icons)
{
    private static readonly string[] EssenceGrades = ["Greater", "Perfect", "Lesser"];

    public PriceQuery? Query => prices.Query("poe2");

    public bool IconsMissing { get; set; }

    public static double? CurrencyCost(IEnumerable<string> names, PriceQuery? query)
    {
        double sum = 0;
        foreach (var name in names)
        {
            var price = query?.Index.ByName(name).Where(e => e.IsExchange).Select(e => (double?)e.Value).FirstOrDefault();
            if (price == null)
                return null;
            sum += price.Value;
        }
        return sum;
    }

    public static double? PlanCost(IEnumerable<(string Currency, double Count)> plan, PriceQuery? query)
    {
        double sum = 0;
        foreach (var (currency, count) in plan)
        {
            if (CurrencyCost([currency], query) is not { } price)
                return null;
            sum += price * count;
        }
        return sum;
    }

    public IReadOnlyList<TextPart> Money(double value, PriceQuery? query)
    {
        if (query == null)
            return [];
        var money = query.MoneyParts(value);
        if (icons.Get("poe2", money.Unit) is { } icon)
            return [money.Amount, new TextPart("", icon)];
        IconsMissing = true;
        return [$"{money.Amount} {money.Symbol}"];
    }

    public List<ImageSource> Icons(IEnumerable<string> names, PriceQuery? query)
    {
        var result = new List<ImageSource>();
        foreach (var name in names)
        {
            var url = query?.Index.ByName(name).Select(e => e.Icon).FirstOrDefault(i => i != null);
            if (icons.GetItem("poe2", name, url) is { } icon)
                result.Add(icon);
            else if (url != null)
                IconsMissing = true;
        }
        return result;
    }

    public SourceChip Chip(SourceOption option, PriceQuery? query)
    {
        // An essence may trade only in other grades: any grade's icon will do.
        string[] names = option.Kind == SourceKind.Essence
            ? [option.Currency, .. EssenceGrades.Select(g => $"{g} {AffixSources.EssenceFamily(option.Currency)}")]
            : [option.Currency];
        var (name, url) = names.Select(n => (n, Url: query?.Index.ByName(n).Select(e => e.Icon).FirstOrDefault(i => i != null)))
            .FirstOrDefault(x => x.Url != null, (option.Currency, null));
        var icon = icons.GetItem("poe2", name, url);
        if (icon == null && url != null)
            IconsMissing = true;
        var (fore, fill) = option.Kind switch
        {
            SourceKind.Orbs => (CraftColors.OrbsText, CraftColors.OrbsFill),
            SourceKind.Desecration => (CraftColors.DesecrationText, CraftColors.DesecrationFill),
            _ => (CraftColors.EssenceText, CraftColors.EssenceFill),
        };
        return new SourceChip(option.Label.Text(), icon, option.Detail.Text(), fore, fill);
    }
}
