namespace PoeHelper.App.ViewModels;

public sealed record LeagueOption(string? League, string Label);

// League choice and price status of one game on the home tab. League = null in an option means automatic.
public sealed partial class GameLeaguesViewModel(PriceCatalog prices, string game) : ObservableObject
{
    private bool _updating;

    [ObservableProperty]
    private IReadOnlyList<LeagueOption> _options = [];

    [ObservableProperty]
    private LeagueOption? _selected;

    [ObservableProperty]
    private string _status = "";

    public string Game => game;

    public void Update()
    {
        var chosen = prices.ChosenLeague(game);
        var current = prices.CurrentLeague(game);
        var options = new List<LeagueOption> { new(null, current != null ? UiText.Format(Strings.League_AutoCurrent, current) : Strings.League_Auto) };
        options.AddRange(prices.Leagues(game).Select(l => new LeagueOption(l, l)));
        if (chosen != null && options.All(o => o.League != chosen))
            options.Add(new LeagueOption(chosen, UiText.Format(Strings.League_Missing, chosen)));

        _updating = true;
        if (!Options.SequenceEqual(options))
            Options = options;
        Selected = Options.First(o => o.League == chosen);
        _updating = false;

        var text = PriceStatusText.Format(prices.Status(game));
        Status = prices.IsLoading(game) && prices.Query(game) != null ? UiText.Format(Strings.League_Updating, text) : text;
    }

    partial void OnSelectedChanged(LeagueOption? value)
    {
        if (!_updating && value != null)
            prices.SetLeague(game, value.League);
    }
}
