using System.IO;

namespace PoeHelper.Collector.Sampling;

internal enum Severity
{
    Info,
    Ok,
    Warning,
    Error,
}

// Message is shown in the collector window, OverlayMessage is its short form over the game.
internal sealed record Report(string Message, string? OverlayMessage, Severity Severity, bool Beep = true);

internal sealed record StepContext(ChecklistRow? Step, string Game, IReadOnlyList<ChecklistRow> Rows);

internal static class SampleReport
{
    public static Report Of(RecordResult result, StepContext context, string corpusRoot) => result switch
    {
        SampleSaved saved => Saved(saved, context, corpusRoot),
        FrameMissing => new Report(
            "Кадр не получен за 500 мс. Игра свёрнута или запущена в exclusive fullscreen? Нужен режим Windowed Fullscreen.",
            "✗ Кадр не получен — нужен режим Windowed Fullscreen", Severity.Error),
        DuplicateSample => new Report(
            "Дубликат: этот предмет в этой же позиции только что снят — пропущено.",
            "⚠ Дубликат — этот предмет только что снят, пропущено", Severity.Warning),
        RecordFailed failed => new Report("Ошибка: " + failed.Error, "✗ Ошибка: " + failed.Error, Severity.Error),
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };

    private static Report Saved(SampleSaved saved, StepContext context, string corpusRoot)
    {
        var meta = saved.Meta;
        var what = What(saved);
        var zone = ScreenZones.Of(meta) is { } z ? $" · зона «{ScreenZones.Name(z)}»" : "";
        var timings = $"клавиша→буфер {Format(meta.KeyToClipboardMs)}, событие→кадр {Format(meta.TriggerToFrameMs)}, " +
                      $"PNG {Format(meta.PngSaveMs)}";
        var details = $"Сохранено: {what}{zone}\n{Path.GetRelativePath(corpusRoot, saved.PngPath)}\n{timings}";
        var copied = saved.Trigger == SampleTrigger.Copy;
        if (copied)
        {
            details += meta.NoAltFrame
                ? $"\nКадр без Alt: сохранён (клавиши отпущены через {Format(saved.ModifiersReleasedMs)})"
                : "\nКадр без Alt: не снят — курсор сдвинулся или клавиши держали дольше 1,5 с";
        }

        var step = context.Step;
        if (!saved.AdvancedKey)
        {
            return new Report(details + "\n⚠ Похоже, нажат Ctrl+C без Alt — нужен Ctrl+Alt+C (тиры модов).",
                "⚠ Нажат Ctrl+C без Alt — переснимите с Ctrl+Alt+C", Severity.Warning);
        }
        if (copied && !meta.NoAltFrame)
        {
            return new Report(details, "⚠ Сохранено, но без кадра без Alt — не двигайте курсор, пока не отпустите Ctrl+Alt",
                Severity.Warning);
        }
        if (step != null && meta.Game == context.Game && step.Entry.Match(meta))
        {
            var progress = context.Rows.FirstOrDefault(r => r.Entry == step.Entry)?.Progress ?? "";
            return new Report(details, $"✓ Засчитано: {step.Label} {progress}{zone}", Severity.Ok);
        }
        if (step != null)
        {
            return new Report(details + $"\nДля текущего шага «{step.Label}» этот снимок не подошёл.",
                $"⚠ Сохранено ({what}{zone}), но не подходит для шага «{step.Label}»", Severity.Warning);
        }
        return new Report(details, $"✓ Сохранено: {what}{zone}", Severity.Ok);
    }

    private static string What(SampleSaved saved)
    {
        var meta = saved.Meta;
        return saved.Trigger switch
        {
            SampleTrigger.Ground when meta.LabelSource == SampleMeta.LabelNone =>
                "предмет на земле (заголовок не распознан — разметим вручную по картинке)",
            SampleTrigger.Ground => $"предмет на земле, распознано: {meta.Rarity} · {string.Join(" / ", meta.Header)}",
            _ when saved.Info == null => "отрицательный пример",
            _ => $"{meta.Rarity} · {meta.ItemClass} · {string.Join(" / ", meta.Header)}",
        };
    }

    private static string Format(double? ms) => ms is null ? "—" : $"{ms:0.#} мс";
}
