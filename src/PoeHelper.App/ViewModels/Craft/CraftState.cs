namespace PoeHelper.App.ViewModels.Craft;

public enum CraftRefresh { All, Targets, Catalog, Layout }

// State shared by the craft panels; the craft view model rebuilds them when it changes.
public sealed partial class CraftState(CraftGoals goals) : ObservableObject
{
    private static readonly int[] TopTierChoices = [0, 3, 2, 1];
    private static readonly string[] Kinds = ["all", "prefix", "suffix"];
    private static readonly string[] Sources = ["all", "orbs", "desecration", "essence"];

    [ObservableProperty]
    private string _ilvlText = "";

    [ObservableProperty]
    private int _kindIndex;

    [ObservableProperty]
    private int _sourceIndex;

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private int _tierIndex;

    [ObservableProperty]
    private string _status = UiText.Format(Strings.Craft_Intro, Strings.Poe2Db_Source);

    public CraftGoals Goals => goals;
    public ModPage? Page { get; set; }
    public ModPool? Pool { get; set; }
    public CraftItem? Item { get; set; }
    public bool Quiet { get; set; }

    public int? Ilvl => int.TryParse(IlvlText.Trim(), out var l) && l > 0 ? l : null;
    public int TopTiers => TierIndex is >= 0 and < 4 ? TopTierChoices[TierIndex] : 0;
    public string Kind => KindIndex is >= 0 and < 3 ? Kinds[KindIndex] : "all";
    public string Source => SourceIndex is >= 0 and < 4 ? Sources[SourceIndex] : "all";

    public event Action<CraftRefresh>? RefreshRequested;

    public CraftAnalysis? Analysis() => Pool != null && Item != null ? CraftAnalysis.Create(Item, Pool) : null;

    public CraftTarget Target(ModPool pool) => goals.Target(pool, TopTiers);

    public void Refresh(CraftRefresh what = CraftRefresh.All)
    {
        if (!Quiet)
            RefreshRequested?.Invoke(what);
    }

    public void SelectKind(string kind) => KindIndex = Math.Max(0, Array.IndexOf(Kinds, kind));

    partial void OnIlvlTextChanged(string value) => Refresh();
    partial void OnKindIndexChanged(int value) => Refresh(CraftRefresh.Layout);
    partial void OnSourceIndexChanged(int value) => Refresh(CraftRefresh.Catalog);
    partial void OnTierIndexChanged(int value) => Refresh(CraftRefresh.Targets);
}
