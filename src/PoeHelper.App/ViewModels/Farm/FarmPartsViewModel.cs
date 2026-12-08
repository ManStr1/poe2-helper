using System.Collections.ObjectModel;
using System.Windows;

namespace PoeHelper.App.ViewModels.Farm;

public sealed partial class FarmPartsViewModel : ObservableObject
{
    private readonly FarmModCatalog _catalog;
    private readonly FarmStatus _status;
    private readonly IDesktop _desktop;
    private FarmPreset? _preset;
    private bool _loading;

    [ObservableProperty]
    private FarmPartRow? _selected;

    [ObservableProperty]
    private int _tabletIndex;

    [ObservableProperty]
    private string _tierMin = "";

    [ObservableProperty]
    private string _tierMax = "";

    [ObservableProperty]
    private int _wantIndex = -1;

    [ObservableProperty]
    private string _wantCount = "";

    public FarmPartsViewModel(FarmModCatalog catalog, FarmStatus status, IDesktop desktop)
    {
        (_catalog, _status, _desktop) = (catalog, status, desktop);
        Thresholds = FarmMods.PropertyNames.Select(p => new FarmThresholdViewModel(p.Key, p.Value, ApplyFields)).ToList();
    }

    public ObservableCollection<FarmPartRow> Rows { get; } = [];
    public IReadOnlyList<string> TabletOptions { get; } = [Strings.Farm_AnyTablet, .. Enum.GetNames<TabletType>()];
    public IReadOnlyList<FarmThresholdViewModel> Thresholds { get; }
    public FarmPart? Current { get; private set; }

    public Visibility WaystoneFields => Current?.Item != FarmItemKind.Tablet ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TabletFields => Current?.Item == FarmItemKind.Tablet ? Visibility.Visible : Visibility.Collapsed;
    public Visibility WantCountVisibility => Current?.Want == FarmWant.AtLeast ? Visibility.Visible : Visibility.Collapsed;

    public event Action<FarmPart?>? Shown;

    // True when the mod rules changed too, not only the part settings.
    public event Action<bool>? Edited;

    public void Show(FarmPreset preset)
    {
        _preset = preset;
        Current = null;
        Rows.Clear();
        foreach (var part in preset.Parts)
            Rows.Add(new FarmPartRow(part));
        if (Rows.Count > 0)
            Selected = Rows[0];
        else
            ShowPart(null);
    }

    public void Reshow()
    {
        var part = Current;
        Current = null;
        ShowPart(part);
    }

    partial void OnSelectedChanged(FarmPartRow? value)
    {
        if (value != null && value.Part != Current)
            ShowPart(value.Part);
    }

    private void ShowPart(FarmPart? part)
    {
        Current = part;
        if (part != null)
        {
            _loading = true;
            TabletIndex = part.Tablet is { } t ? (int)t + 1 : 0;
            TierMin = part.TierMin > 0 ? part.TierMin.ToString() : "";
            TierMax = part.TierMax > 0 ? part.TierMax.ToString() : "";
            WantIndex = (int)part.Want;
            WantCount = part.WantCount.ToString();
            foreach (var box in Thresholds)
            {
                box.Loading = true;
                box.Text = part.Thresholds.TryGetValue(box.Kind, out var v) && v > 0 ? v.ToString() : "";
                box.Loading = false;
            }
            _loading = false;
        }
        NotifyFieldVisibility();
        Shown?.Invoke(part);
    }

    private void NotifyFieldVisibility()
    {
        OnPropertyChanged(nameof(WaystoneFields));
        OnPropertyChanged(nameof(TabletFields));
        OnPropertyChanged(nameof(WantCountVisibility));
    }

    partial void OnTabletIndexChanged(int value) => ApplyFields();
    partial void OnTierMinChanged(string value) => ApplyFields();
    partial void OnTierMaxChanged(string value) => ApplyFields();
    partial void OnWantIndexChanged(int value) => ApplyFields();
    partial void OnWantCountChanged(string value) => ApplyFields();

    private void ApplyFields()
    {
        if (_loading || Current is not { } part)
            return;
        var rulesChanged = false;
        if (part.Item == FarmItemKind.Tablet)
            rulesChanged = ApplyTablet(part, TabletIndex > 0 ? (TabletType)(TabletIndex - 1) : null);
        else
        {
            part.TierMin = Int(TierMin, 1, 16);
            part.TierMax = Int(TierMax, 1, 16);
            foreach (var box in Thresholds)
            {
                if (Int(box.Text, 1, 999) is var v and > 0)
                    part.Thresholds[box.Kind] = v;
                else
                    part.Thresholds.Remove(box.Kind);
            }
        }
        if (WantIndex >= 0)
            part.Want = (FarmWant)WantIndex;
        part.WantCount = Math.Max(1, Int(WantCount, 1, 20));
        NotifyFieldVisibility();
        Edited?.Invoke(rulesChanged);
    }

    private bool ApplyTablet(FarmPart part, TabletType? tablet)
    {
        if (tablet == part.Tablet)
            return false;
        part.Tablet = tablet;
        // Marks on mods the new tablet type never rolls would linger in the list, regex and trade query.
        if (tablet != null && _catalog.Get(FarmItemKind.Tablet) is { } data)
        {
            var fits = data.Pool.Mods.Where(m => m.Tablet == null || m.Tablet == tablet)
                .Select(m => m.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var removed = part.Rules.RemoveAll(r => !fits.Contains(r.ModKey));
            if (removed > 0)
                _status.Text = UiText.Format(Strings.Farm_TabletMarksRemoved, removed, tablet);
        }
        return true;
    }

    private static int Int(string text, int min, int max) => int.TryParse(text.Trim(), out var v) ? Math.Clamp(v, min, max) : 0;

    [RelayCommand]
    private void AddWaystone() => Add(new FarmPart { Item = FarmItemKind.Waystone });

    [RelayCommand]
    private void AddTablet() => Add(new FarmPart { Item = FarmItemKind.Tablet });

    private void Add(FarmPart part)
    {
        if (_preset == null)
            return;
        _preset.Parts.Add(part);
        var row = new FarmPartRow(part);
        Rows.Add(row);
        Selected = row;
        Edited?.Invoke(false);
    }

    [RelayCommand]
    private void Delete()
    {
        if (_preset == null || Selected is not { } row)
            return;
        if (row.Part.Rules.Count > 0 && !_desktop.Confirm(UiText.Format(Strings.Farm_ConfirmRemovePart, row.Part.Label.Text())))
            return;
        var index = Rows.IndexOf(row);
        _preset.Parts.Remove(row.Part);
        Rows.Remove(row);
        Current = null;
        if (Rows.Count > 0)
            Selected = Rows[Math.Min(index, Rows.Count - 1)];
        else
            ShowPart(null);
        Edited?.Invoke(false);
    }
}
