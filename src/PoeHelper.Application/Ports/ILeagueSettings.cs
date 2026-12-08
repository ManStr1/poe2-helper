namespace PoeHelper.Application.Ports;

public interface ILeagueSettings
{
    IReadOnlyDictionary<string, string> ChosenLeagues();

    void SaveLeague(string game, string? league);
}
