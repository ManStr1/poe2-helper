namespace PoeHelper.Collector.ViewModels;

internal sealed record GameColumn(string Header, IReadOnlyList<ChecklistRow> Steps, IReadOnlyList<ChecklistRow> Coverage)
{
    public static readonly GameColumn Empty = new("", [], []);

    public static GameColumn From(string label, IReadOnlyList<ChecklistRow> rows, int sampleCount) => new(
        $"{label} — P0 (всего снимков: {sampleCount})",
        rows.Where(r => r.Entry.Zone == null).ToList(),
        rows.Where(r => r.Entry.Zone != null).ToList());
}
