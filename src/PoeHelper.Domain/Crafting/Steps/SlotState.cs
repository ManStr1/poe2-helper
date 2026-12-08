namespace PoeHelper.Domain.Crafting;

internal sealed record PresentMod(AffixKind Kind, int Level, IReadOnlyList<string> Families, string? Ladder, bool Fractured, bool Desecrated,
    int Tier = 1, bool AnyTier = false);

internal sealed record SlotState(IReadOnlyList<PresentMod> Mods, int MaxPrefixes, int MaxSuffixes)
{
    public int Count(AffixKind kind) => Mods.Count(m => m.Kind == kind);
    public bool Free(AffixKind kind) => Count(kind) < (kind == AffixKind.Prefix ? MaxPrefixes : MaxSuffixes);
    public HashSet<string> Families => Mods.SelectMany(m => m.Families).ToHashSet();
    public SlotState Without(PresentMod p) => this with { Mods = Mods.Where(m => !ReferenceEquals(m, p)).ToList() };
    public SlotState With(AffixMod m) => this with
    {
        Mods = [.. Mods, new PresentMod(m.Kind, m.Level, m.Families, m.LadderKey, false, false, m.Tier, m.Source == AffixSource.Essence)],
    };
}
