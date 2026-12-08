namespace PoeHelper.Domain.Common;

/// <summary>
/// User-facing text as a code plus arguments; the presentation layer renders it. Arguments may be numbers, game names
/// (kept untranslated), enums or nested phrases.
/// </summary>
public sealed class Phrase : IEquatable<Phrase>
{
    private Phrase(PhraseKey key, IReadOnlyList<object> args) => (Key, Args) = (key, args);

    public PhraseKey Key { get; }
    public IReadOnlyList<object> Args { get; }

    /// <summary>Game text shown as is, e.g. a currency or mod name.</summary>
    public string? Literal => Key == PhraseKey.Literal ? (string)Args[0] : null;

    public static Phrase Of(PhraseKey key, params object[] args) => new(key, args);

    public static Phrase Join(IEnumerable<Phrase> parts) => new(PhraseKey.Joined, parts.Cast<object>().ToList());

    public static Phrase Lines(IEnumerable<Phrase> lines) => new(PhraseKey.Lines, lines.Cast<object>().ToList());

    public static implicit operator Phrase(string literal) => new(PhraseKey.Literal, [literal]);

    public bool Is(PhraseKey key) => Key == key;

    public bool Equals(Phrase? other) => other is not null && Key == other.Key && Args.SequenceEqual(other.Args);

    public override bool Equals(object? obj) => Equals(obj as Phrase);

    public override int GetHashCode() => Args.Aggregate(Key.GetHashCode(), HashCode.Combine);

    public static bool operator ==(Phrase? a, Phrase? b) => a?.Equals(b) ?? b is null;

    public static bool operator !=(Phrase? a, Phrase? b) => !(a == b);

    public override string ToString() => Literal ?? $"{Key}({string.Join(", ", Args)})";
}
