using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace PoeHelper.App.Services;

public sealed class FarmCopyCheck(
    FarmViewModel farm, FarmModCatalog catalog, ClipboardController clipboard, PlatePresenter plate, LiveStatus status,
    ILogger<FarmCopyCheck> log) : IFarmItemCheck
{
    public async Task CheckAsync(string itemText, FarmItemKind kind, CopyContext copy)
    {
        if (farm.ActivePreset is not { } preset)
        {
            clipboard.ShowNote(Strings.FarmCheck_NoPreset, copy);
            return;
        }
        if (catalog.Get(kind) == null)
            clipboard.ShowNote(Strings.FarmCheck_LoadingMods, copy);
        await catalog.EnsureAsync(kind);
        var verdict = FarmVerdict.Check(itemText, preset, k => catalog.Get(k)?.Pool);
        if (verdict == null)
        {
            clipboard.ShowNote(Strings.FarmCheck_ModsFailed, copy);
            return;
        }
        plate.ShowVerdict(verdict, preset.Name, copy.Anchor, copy.Game.Screen, copy.Cursor);
        var result = verdict.Best == null ? Strings.FarmCheck_NoParts : verdict.Ok ? Strings.FarmCheck_Fits : Strings.FarmCheck_DoesNotFit + string.Join("; ", verdict.Best.Problems.Select(p => p.Text()));
        var ms = Stopwatch.GetElapsedTime(copy.EventTs).TotalMilliseconds;
        log.LogInformation("Ctrl+Alt+C '{Base}' -> farm preset '{Preset}': {Result}; clipboard to plate {Ms:0.0} ms", verdict.BaseType, preset.Name, result, ms);
        status.Current = $"Ctrl+Alt+C: {verdict.BaseType} — {result}";
    }
}
