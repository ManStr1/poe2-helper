using System.Windows.Media;
using static PoeHelper.App.Formatting.CraftText;

namespace PoeHelper.App.ViewModels.Craft;

// Pool: the Abyssal Echoes omen lets the options be rerolled once from it; null when that is used up or absent.
public sealed record SandboxReveal(int Index, IReadOnlyList<AffixMod> Options, IReadOnlyList<AffixMod>? Pool = null);

// A copy of the item that currency is tried on: steps can be undone, the journal lists what each changed.
public sealed class SandboxSession
{
    private sealed record Snapshot(CraftItem Item, SandboxReveal? Reveal, double Spent, bool SpentKnown, int LogCount);

    private readonly List<Snapshot> _history = [];

    public Random Rng { get; } = new();
    public List<SandboxLogRow> Log { get; } = [];
    public bool IsOn { get; private set; }
    public bool IsBlank { get; private set; }
    public CraftItem? Base { get; private set; }
    public SandboxReveal? Reveal { get; set; }
    public double Spent { get; private set; }
    public bool SpentKnown { get; private set; } = true;
    public bool CanUndo => _history.Count > 0;
    public CraftItem? Previous => IsOn && _history.Count > 0 ? _history[^1].Item : null;

    public void Start(CraftItem item, bool blank)
    {
        Reset();
        (Base, IsBlank, IsOn) = (item, blank, true);
    }

    public void Reset()
    {
        (IsOn, IsBlank, Base, Reveal, Spent, SpentKnown) = (false, false, null, null, 0, true);
        _history.Clear();
        Log.Clear();
    }

    public void Push(CraftItem current, CraftItem item, string label, string summary, double? cost, IReadOnlyList<TextPart> costText,
        IReadOnlyList<ImageSource> icons)
    {
        _history.Add(new Snapshot(current, Reveal, Spent, SpentKnown, Log.Count));
        Reveal = null;
        if (cost is { } c)
            Spent += c;
        else
            SpentKnown = false;
        Log.Add(new SandboxLogRow($"{Log.Count + 1}.", label, summary, costText, icons, Changes(current, item)));
    }

    // The item before the last step; null when there is nothing to undo.
    public CraftItem? Undo()
    {
        if (_history.Count == 0)
            return null;
        var last = _history[^1];
        _history.RemoveAt(_history.Count - 1);
        (Reveal, Spent, SpentKnown) = (last.Reveal, last.Spent, last.SpentKnown);
        Log.RemoveRange(last.LogCount, Log.Count - last.LogCount);
        return last.Item;
    }

    // Rarity change, fractured mod, removed and added mods.
    private static List<SandboxChange> Changes(CraftItem before, CraftItem after)
    {
        var changes = new List<SandboxChange>();
        if (before.Rarity != after.Rarity)
            changes.Add(new("→", RarityLabel(after.Rarity).ToLowerInvariant(), CraftColors.LogChanged));
        var removed = before.Mods.Where(m => !after.Mods.Contains(m)).ToList();
        var added = after.Mods.Where(m => !before.Mods.Contains(m)).ToList();
        foreach (var mod in added.ToList())
        {
            if (removed.FirstOrDefault(r => r with { Origin = mod.Origin } == mod) is not { } was)
                continue;
            changes.Add(new("◆", Strings.Sandbox_Fractured + ShortMod(mod), CraftColors.LogChanged));
            removed.Remove(was);
            added.Remove(mod);
        }
        // A hidden desecrated mod is not removed on reveal: it becomes the chosen one.
        changes.AddRange(removed.Where(m => m.Name != null).Select(m => new SandboxChange("−", ShortMod(m), CraftColors.LogRemoved)));
        changes.AddRange(added.Select(m => new SandboxChange("+", ShortMod(m), CraftColors.LogAdded)));
        return changes;
    }
}
