using System.Text.Json.Nodes;
using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Storage;

public sealed class LeagueSettings(JsonSettingsFile file) : ILeagueSettings
{
    public IReadOnlyDictionary<string, string> ChosenLeagues()
    {
        var result = new Dictionary<string, string>();
        if (file.Read() is not { } json)
            return result;
        foreach (var game in NinjaGame.All)
            if (json[Key(game.Id)] is JsonValue v && v.TryGetValue<string>(out var league) && league.Length > 0)
                result[game.Id] = league;
        return result;
    }

    public void SaveLeague(string game, string? league) => file.Merge(json =>
    {
        if (league == null)
            json.Remove(Key(game));
        else
            json[Key(game)] = league;
    });

    private static string Key(string game) => game + "League";
}
