using System.Text.RegularExpressions;

namespace PoeHelper.Domain.Zones;

public sealed partial record AreaEntered(string Code, int Level, bool Initial = false, long Seed = 0)
{
    public bool IsCampaign => CampaignCode().IsMatch(Code) && !ZoneGuide.IsTown(Code);

    public static AreaEntered? Parse(string clientLogLine) =>
        AreaLine().Match(clientLogLine) is { Success: true } m
            ? new AreaEntered(m.Groups[2].Value, int.Parse(m.Groups[1].Value),
                Seed: m.Groups[3].Success && long.TryParse(m.Groups[3].Value, out var seed) ? seed : 0)
            : null;

    [GeneratedRegex(@"^(C_)?(G\d|P\d)_")]
    private static partial Regex CampaignCode();

    [GeneratedRegex(@"Generating level (\d+) area ""([^""]+)""(?: with seed (\d+))?")]
    private static partial Regex AreaLine();
}
