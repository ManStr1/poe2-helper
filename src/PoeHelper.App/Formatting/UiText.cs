using System.Globalization;

namespace PoeHelper.App.Formatting;

public static class UiText
{
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);
}
