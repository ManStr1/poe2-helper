using System.Globalization;
using System.Resources;

namespace PoeHelper.Application.Text;

public static class PhraseText
{
    private static readonly ResourceManager Resources = new("PoeHelper.Application.Text.Phrases", typeof(PhraseText).Assembly);

    public static string Text(this Phrase phrase) => phrase.Key switch
    {
        PhraseKey.Literal => phrase.Literal!,
        PhraseKey.Joined => string.Join("; ", phrase.Args.Select(Arg)),
        PhraseKey.Lines => string.Join("\n", phrase.Args.Select(Arg)),
        PhraseKey.PageName => Lookup("Page_", phrase.Args[0]),
        PhraseKey.AttributeSet => Lookup("Attributes_", phrase.Args[0]),
        _ => Format(Template(phrase.Key.ToString()), phrase.Args.Select(Arg).ToArray()),
    };

    public static string Text(this Enum value) => Lookup(value.GetType().Name + "_", value);

    public static string NinjaCategory(string type) => Lookup("NinjaCategory_", type);

    public static string Template(string name) =>
        Resources.GetString(name, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(name);

    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Lookup(string prefix, object id) =>
        Resources.GetString(prefix + id, CultureInfo.CurrentUICulture) ?? id.ToString()!;

    private static object Arg(object arg) => arg switch
    {
        Phrase phrase => phrase.Text(),
        Enum value => value.Text(),
        _ => arg,
    };
}
