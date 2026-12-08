namespace PoeHelper.App.Services;

public sealed partial class LiveStatus : ObservableObject
{
    private static readonly string NotYet = Strings.Status_WaitingForGame;

    [ObservableProperty]
    private string _game = "—";

    [ObservableProperty]
    private string _current = "";

    [ObservableProperty]
    private string _timing = NotYet;

    [ObservableProperty]
    private string _performance = NotYet;
}
