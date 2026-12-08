namespace PoeHelper.Collector.Guide;

// Hints: one per next sample of the step, the last one repeats.
// Tag: the situation preselected while the step is current. Zone: a 3x3 screen cell (col + row * 3).
internal sealed record ChecklistEntry(
    string Label,
    int Need,
    Func<SampleMeta, bool> Match,
    string[] Hints,
    string? Tag = null,
    bool Negative = false,
    int? Zone = null,
    bool Ground = false)
{
    public string Keys => Negative ? "Наведите курсор и нажмите F9"
        : Ground ? "Наведите курсор на подпись предмета на земле (появится тултип) и нажмите F8"
        : Zone != null ? "Предмет в интерфейсе — Ctrl+Alt+C; предмет на земле — F8"
        : "Наведите курсор на предмет и нажмите Ctrl+Alt+C";

    public string HintFor(int have) => Hints.Length == 0 ? "" : Hints[Math.Min(have, Hints.Length - 1)];
}

internal sealed record ChecklistRow(ChecklistEntry Entry, int Have, bool Skipped, bool Current)
{
    public string Label => Entry.Label;
    public bool Done => Have >= Entry.Need;
    public string Mark => Done ? "✓" : Current ? "▶" : Skipped ? "–" : "";
    public string Progress => $"{Have}/{Entry.Need}";
    public string ZoneName => Entry.Zone is { } zone ? ScreenZones.Name(zone) : "";
}

internal sealed record TagOption(string Value, string Label);
