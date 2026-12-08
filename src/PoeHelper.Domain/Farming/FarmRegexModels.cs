namespace PoeHelper.Domain.Farming;

public sealed record FarmRegexResult(string Text, IReadOnlyList<Phrase> Warnings)
{
    public int Length => Text.Length;
    public IReadOnlyList<FarmRegexTerm> Terms { get; init; } = [];
}

public enum FarmTermKind { Filter, Want, Avoid, Raw }

public sealed record FarmRegexTerm(string Text, FarmTermKind Kind);

public sealed record SearchTerm(string Pattern, bool Negated);
