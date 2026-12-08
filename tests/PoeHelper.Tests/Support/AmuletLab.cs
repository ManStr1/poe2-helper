
namespace PoeHelper.Tests.Support;

public sealed class AmuletLab
{
    public const int ItemLevel = 82;

    private readonly Random _rng;

    public AmuletLab(int seed)
    {
        _rng = new Random(seed);
        White = BlankItems.For(Page, ItemLevel);
    }

    public static ModPage Page { get; } = ModPages.All.First(p => p.Id == "Amulets");

    public static ModPool Pool => TestData.ModPool(Page.Id);

    public Random Rng => _rng;

    public CraftItem White { get; }

    public static CraftAnalysis Analyze(CraftItem item) => CraftAnalysis.Create(item, Pool);

    public static HashSet<string> Ladders(string text) =>
        Pool.Normal.Where(m => m.Text.Contains(text, StringComparison.Ordinal)).Select(m => m.LadderKey).ToHashSet();

    public static CraftTarget Target(params string[] texts) =>
        new(texts.SelectMany(Ladders).ToHashSet());

    public static int Reached(CraftItem item, CraftTarget target) => NextStep.Reached(Analyze(item), target);

    public static bool Has(CraftItem item, string text) => item.Mods.Any(m => m.Lines.Any(l => l.Contains(text, StringComparison.Ordinal)));

    public CraftItem Apply(CraftItem item, StepSpec spec) => CraftSim.Apply(Analyze(item), spec, _rng).Item;

    public CraftItem Magic() => Apply(White, new StepSpec(StepAction.Add, Rarity: "Magic"));

    public CraftItem RareOfTwoExalts(Func<CraftItem, bool> accept)
    {
        while (true)
        {
            var item = Apply(Magic(), new StepSpec(StepAction.Add, Rarity: "Rare"));
            item = Apply(Apply(item, new StepSpec(StepAction.Add)), new StepSpec(StepAction.Add));
            if (accept(item))
                return item;
        }
    }

    public CraftItem MagicWhere(Func<CraftItem, bool> accept, int mods)
    {
        while (true)
        {
            var item = Magic();
            if (mods == 2)
                item = Apply(item, new StepSpec(StepAction.Add));
            if (item.Mods.Count == mods && accept(item))
                return item;
        }
    }
}
