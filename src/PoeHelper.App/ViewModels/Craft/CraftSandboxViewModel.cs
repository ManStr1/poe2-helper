using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Microsoft.Extensions.Logging;
using static PoeHelper.App.Formatting.CraftText;

namespace PoeHelper.App.ViewModels.Craft;

// Sandbox: next-step actions applied to a copy of the item with a random outcome (CraftSim).
public sealed partial class CraftSandboxViewModel(CraftState state, CraftPricing pricing, ILogger<CraftSandboxViewModel> log)
    : ObservableObject
{
    private const int RepeatLimit = 1000;
    private static readonly string RevealFirst = Strings.Sandbox_RevealFirst;

    private readonly SandboxSession _session = new();

    [ObservableProperty]
    private bool _isOn;

    [ObservableProperty]
    private IReadOnlyList<TextPart> _summary = [];

    [ObservableProperty]
    private bool _canUndo;

    [ObservableProperty]
    private IReadOnlyList<SandboxRevealRow> _revealRows = [];

    [ObservableProperty]
    private Visibility _rerollVisibility = Visibility.Collapsed;

    [ObservableProperty]
    private IReadOnlyList<SandboxLogRow>? _log;

    public Visibility PanelVisibility => IsOn ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ButtonVisibility => IsOn ? Visibility.Collapsed : Visibility.Visible;
    public string CardTitle => IsOn ? Strings.Sandbox_Title : Strings.Sandbox_ItemTitle;
    public Visibility RevealVisibility => RevealRows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility LogVisibility => Log is { Count: > 0 } ? Visibility.Visible : Visibility.Collapsed;
    public CraftItem? Previous => _session.Previous;

    partial void OnIsOnChanged(bool value)
    {
        OnPropertyChanged(nameof(PanelVisibility));
        OnPropertyChanged(nameof(ButtonVisibility));
        OnPropertyChanged(nameof(CardTitle));
    }

    partial void OnRevealRowsChanged(IReadOnlyList<SandboxRevealRow> value) => OnPropertyChanged(nameof(RevealVisibility));
    partial void OnLogChanged(IReadOnlyList<SandboxLogRow>? value) => OnPropertyChanged(nameof(LogVisibility));

    public void Reset() => _session.Reset();

    // Leaves the sandbox: the item goes back to the one it started from.
    public void Leave()
    {
        if (!_session.IsOn)
            return;
        state.Item = _session.IsBlank ? null : _session.Base;
        _session.Reset();
    }

    public void Show()
    {
        IsOn = _session.IsOn;
        if (!IsOn)
        {
            (Log, RevealRows, RerollVisibility) = (null, [], Visibility.Collapsed);
            return;
        }
        var steps = _session.Log.Count;
        IReadOnlyList<TextPart> spent = _session.Spent > 0 ? pricing.Money(_session.Spent, pricing.Query) : ["0"];
        Summary = steps == 0
            ? [Strings.Sandbox_Hint]
            : [UiText.Format(Strings.Sandbox_Spent, steps), .. spent, _session.SpentKnown ? "" : Strings.Sandbox_SpentPartial];
        CanUndo = _session.CanUndo;
        RevealRows = _session.Reveal is { } reveal ? Options(reveal) : [];
        RerollVisibility = _session.Reveal?.Pool != null ? Visibility.Visible : Visibility.Collapsed;
        Log = Enumerable.Reverse(_session.Log).ToList();
    }

    private List<SandboxRevealRow> Options(SandboxReveal reveal)
    {
        var ilvl = state.Item?.ItemLevel ?? 0;
        return reveal.Options.Select((o, i) =>
        {
            var best = state.Pool?.Ladder(o).Where(x => x.Level <= ilvl).Select(x => (int?)x.Tier).Min();
            return new SandboxRevealRow(i, o.Text, $"{o.Name} · T{o.Tier}" + (best is { } b && b < o.Tier ? UiText.Format(Strings.Sandbox_RevealCanBe, b) : Strings.Sandbox_RevealBest), o);
        }).ToList();
    }

    private bool Start()
    {
        if (state.Pool == null || state.Page is not { } page)
        {
            state.Status = Strings.Sandbox_ChoosePage;
            return false;
        }
        var blank = state.Item == null;
        if (blank)
        {
            var ilvl = state.Ilvl ?? 82;
            state.Item = BlankItems.For(page, ilvl);
            state.Quiet = true;
            state.IlvlText = ilvl.ToString(CultureInfo.InvariantCulture);
            state.Quiet = false;
        }
        _session.Start(state.Item!, blank);
        return true;
    }

    private bool Ready()
    {
        if (!_session.IsOn && !Start())
            return false;
        if (_session.Reveal == null)
            return true;
        state.Status = RevealFirst;
        return false;
    }

    private void Push(CraftItem item, string label, string summary, double? cost, IReadOnlyList<ImageSource> icons)
    {
        var costText = cost is > 0 ? pricing.Money(cost.Value, pricing.Query) : [];
        _session.Push(state.Item!, item, label, summary, cost, costText, icons);
        state.Item = item;
    }

    [RelayCommand]
    private void Toggle()
    {
        if (_session.IsOn)
            Exit();
        else if (Start())
            state.Refresh();
    }

    [RelayCommand]
    private void Apply(CraftStepRow row)
    {
        if (row.Result.Spec is not { } spec || !Ready())
            return;
        var analysis = CraftAnalysis.Create(state.Item!, state.Pool!);
        var result = CraftSim.Apply(analysis, spec, _session.Rng);
        if (ReferenceEquals(result.Item, analysis.Item))
        {
            state.Status = UiText.Format(Strings.Sandbox_Applied, row.Label, result.Summary.Text());
            state.Refresh();
            return;
        }
        Push(result.Item, row.Label, result.Summary.Text(), CraftPricing.CurrencyCost(row.Result.Currencies, pricing.Query), row.Icons);
        if (result.RevealIndex is { } index && result.RevealOptions is { Count: > 0 } options)
            _session.Reveal = new SandboxReveal(index, options, result.RevealPool);
        state.Refresh();
    }

    // Repeats the action until the item holds more targets, or more targets meeting their value thresholds, than before;
    // the journal gets one entry.
    [RelayCommand]
    private void Repeat(CraftStepRow row)
    {
        if (row.Result.Spec is not { } spec || state.Pool is not { } pool || !Ready())
            return;
        var target = state.Target(pool);
        var item = state.Item!;
        var start = TargetProgress.Of(CraftAnalysis.Create(item, pool), target);
        var (attempts, reached, stop) = (0, false, (string?)null);
        var watch = Stopwatch.StartNew();
        while (attempts < RepeatLimit)
        {
            var analysis = CraftAnalysis.Create(item, pool);
            var result = CraftSim.Apply(analysis, spec, _session.Rng);
            if (ReferenceEquals(result.Item, analysis.Item))
            {
                stop = result.Summary.Text();
                break;
            }
            attempts++;
            item = result.Item;
            if (TargetProgress.Of(CraftAnalysis.Create(item, pool), target).IsBetterThan(start))
            {
                reached = true;
                break;
            }
        }
        if (attempts == 0)
        {
            state.Status = UiText.Format(Strings.Sandbox_Applied, row.Label, stop ?? Strings.Sandbox_NothingChanged);
            return;
        }
        var each = CraftPricing.CurrencyCost(row.Result.Currencies, pricing.Query);
        var summary = reached ? UiText.Format(Strings.Sandbox_ReachedOn, attempts)
            : stop != null ? UiText.Format(Strings.Sandbox_StoppedAfter, attempts, AttemptsEnding(attempts), stop)
            : UiText.Format(Strings.Sandbox_NoTargetAfter, attempts, AttemptsEnding(attempts));
        Push(item, $"{row.Label} ×{attempts}", summary, each * attempts, row.Icons);
        var expected = row.Result.Good > 0 ? UiText.Format(Strings.Sandbox_ExpectedTries, Math.Ceiling(1 / row.Result.Good)) : "";
        state.Status = UiText.Format(Strings.Sandbox_AppliedRepeat, row.Label, summary, expected);
        log.LogInformation("Sandbox: {Label} x{Attempts}, {Outcome}, {Ms} ms", row.Label, attempts, reached ? "target reached" : "no target",
            watch.ElapsedMilliseconds);
        state.Refresh();
    }

    [RelayCommand]
    private void Reroll()
    {
        if (_session.Reveal is not { Pool: { } pool } reveal)
            return;
        _session.Reveal = reveal with { Options = CraftSim.RevealOptions(pool, _session.Rng), Pool = null };
        state.Status = Strings.Sandbox_Rerolled;
        state.Refresh();
    }

    [RelayCommand]
    private void Reveal(SandboxRevealRow choice)
    {
        if (_session.Reveal is not { } reveal)
            return;
        var item = CraftSim.Reveal(state.Item!, reveal.Index, choice.Mod, _session.Rng);
        Push(item, Strings.Sandbox_Reveal, Strings.Sandbox_Chosen + CraftSim.Describe(item.Mods[reveal.Index]).Text(), 0, []);
        state.Refresh();
    }

    [RelayCommand]
    private void Undo()
    {
        if (_session.Undo() is not { } item)
            return;
        state.Item = item;
        state.Refresh();
    }

    [RelayCommand]
    private void Restart()
    {
        if (!_session.IsOn || _session.Base is not { } start)
            return;
        _session.Start(start, _session.IsBlank);
        state.Item = start;
        state.Refresh();
    }

    [RelayCommand]
    private void Exit()
    {
        if (!_session.IsOn)
            return;
        Leave();
        state.Refresh();
    }
}
