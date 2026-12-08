namespace PoeHelper.Domain.Crafting;

public sealed record CraftTarget(IReadOnlySet<string> Ladders, int TopTiers = 0, IReadOnlySet<string>? NormalOnly = null,
    IReadOnlyDictionary<string, int>? MaxTier = null, IReadOnlyDictionary<string, double>? MinValue = null,
    IReadOnlyDictionary<string, int>? ValueTier = null)
{
    public bool CountsDesecrated(string ladder) => NormalOnly?.Contains(ladder) != true;

    public bool TierOk(string ladder, int tier, int bestAtIlvl) =>
        (MaxTier != null && MaxTier.TryGetValue(ladder, out var max)
            ? tier <= max
            : TopTiers <= 0 || tier <= bestAtIlvl + TopTiers - 1) &&
        (ValueTier == null || !ValueTier.TryGetValue(ladder, out var worst) || tier <= worst);
}
