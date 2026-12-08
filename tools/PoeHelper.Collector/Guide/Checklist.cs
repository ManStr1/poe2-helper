namespace PoeHelper.Collector.Guide;

internal static class Checklist
{
    public static readonly TagOption[] Tags =
    [
        new("", "— нет —"),
        new("edge-top", "Край экрана: верх"),
        new("edge-bottom", "Край экрана: низ"),
        new("edge-left", "Край экрана: лево"),
        new("edge-right", "Край экрана: право"),
        new("comparison", "Сравнение с надетым"),
        new("inventory", "Фон: инвентарь"),
        new("stash", "Фон: тайник"),
        new("vendor", "Фон: торговец"),
        new("trade", "Фон: окно трейда"),
        new("large-item", "Крупный предмет"),
        new("ground-bright", "Земля: светлая локация"),
        new("ground-dark", "Земля: тёмная локация"),
        new("chat-link", "Ссылка в чате"),
        new("alt-held", "Зажат Alt"),
        new("long", "Очень длинный тултип"),
        new("short", "Очень короткий тултип"),
        new("cursor-overlap", "Курсор перекрывает тултип"),
    ];

    public static IReadOnlyList<ChecklistEntry> ForGame(string game) => game == Games.Poe2 ? ChecklistSteps.Poe2 : ChecklistSteps.Poe1;

    public static string TagLabel(string tag) => Tags.FirstOrDefault(t => t.Value == tag)?.Label ?? tag;

    // The current step is the first one that is neither done nor skipped.
    public static List<ChecklistRow> Evaluate(string game, IReadOnlyList<SampleMeta> samples, IReadOnlySet<string> skipped)
    {
        var rows = new List<ChecklistRow>();
        var currentFound = false;
        foreach (var entry in ForGame(game))
        {
            var have = samples.Count(s => s.Game == game && entry.Match(s));
            var isSkipped = skipped.Contains(entry.Label);
            var isCurrent = !currentFound && have < entry.Need && !isSkipped;
            currentFound |= isCurrent;
            rows.Add(new ChecklistRow(entry, have, isSkipped, isCurrent));
        }
        return rows;
    }
}

internal static class ScreenZones
{
    private static readonly string[] RowNames = ["Верх", "Середина", "Низ"];
    private static readonly string[] ColNames = ["слева", "по центру", "справа"];

    public static int? Of(SampleMeta s)
    {
        if (s.FrameWidth <= 0 || s.FrameHeight <= 0)
            return null;
        var col = Math.Clamp(s.CursorX * 3 / s.FrameWidth, 0, 2);
        var row = Math.Clamp(s.CursorY * 3 / s.FrameHeight, 0, 2);
        return col + row * 3;
    }

    public static string Name(int zone) => $"{RowNames[zone / 3]} {ColNames[zone % 3]}";
}

internal static class Games
{
    public const string Poe1 = "poe1";
    public const string Poe2 = "poe2";

    public static string Label(string game) => game == Poe2 ? "PoE 2" : "PoE 1";
}
