namespace PoeHelper.Collector.Guide;

internal sealed record GuideStep(string Header, string Title, string Hint, string Keys)
{
    public static readonly GuideStep Empty = new("", "", "", "");
}

internal sealed record GuideState(
    IReadOnlyList<ChecklistRow> Poe1,
    IReadOnlyList<ChecklistRow> Poe2,
    IReadOnlyList<ChecklistRow> Rows,
    ChecklistRow? Current,
    GuideStep Step,
    bool StepChanged);

internal sealed class GuideTracker(CorpusStore store)
{
    private readonly Dictionary<string, HashSet<string>> _skipped = new() { [Games.Poe1] = [], [Games.Poe2] = [] };
    private string? _stepKey;

    public bool HasSkipped(string game) => _skipped[game].Count > 0;

    public void Skip(string game, ChecklistRow step) => _skipped[game].Add(step.Label);

    public void Unskip(string game) => _skipped[game].Clear();

    public int SampleCount(string game) => store.Samples.Count(s => s.Game == game);

    public GuideState Evaluate(string game)
    {
        var poe1 = Checklist.Evaluate(Games.Poe1, store.Samples, _skipped[Games.Poe1]);
        var poe2 = Checklist.Evaluate(Games.Poe2, store.Samples, _skipped[Games.Poe2]);
        var rows = game == Games.Poe2 ? poe2 : poe1;
        var current = rows.FirstOrDefault(r => r.Current);

        var stepKey = current == null ? null : game + "|" + current.Label;
        var changed = stepKey != _stepKey;
        _stepKey = stepKey;
        return new GuideState(poe1, poe2, rows, current, Describe(game, rows, current), changed);
    }

    private static GuideStep Describe(string game, IReadOnlyList<ChecklistRow> rows, ChecklistRow? current)
    {
        var skippedCount = rows.Count(r => r.Skipped && !r.Done);
        var header = $"{Games.Label(game)} · P0: готово {rows.Count(r => r.Done)} из {rows.Count}" +
                     (skippedCount > 0 ? $", пропущено {skippedCount}" : "");
        if (current == null)
        {
            return rows.All(r => r.Done)
                ? new GuideStep(header, "P0 собран полностью", "Дополнительные снимки тоже пригодятся.", "")
                : new GuideStep(header, "Остались только пропущенные шаги",
                    "Если появилась возможность их снять — «Вернуть пропущенные» в окне сборщика.", "");
        }

        var entry = current.Entry;
        var keys = entry.Keys + " · F10 — пропустить";
        if (entry.Tag != null)
            keys += $" · ситуация: {Checklist.TagLabel(entry.Tag)}";
        return new GuideStep(header, $"{entry.Label} — снимок {current.Have + 1} из {entry.Need}", entry.HintFor(current.Have), keys);
    }
}
