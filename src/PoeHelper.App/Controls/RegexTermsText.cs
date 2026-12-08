using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;

namespace PoeHelper.App.Controls;

// Regex terms colored by kind; the accessible name carries the plain regex.
public static class RegexTermsText
{
    public static readonly DependencyProperty ResultProperty = DependencyProperty.RegisterAttached(
        "Result", typeof(FarmRegexResult), typeof(RegexTermsText), new PropertyMetadata(null, OnResultChanged));

    public static FarmRegexResult? GetResult(DependencyObject d) => (FarmRegexResult?)d.GetValue(ResultProperty);

    public static void SetResult(DependencyObject d, FarmRegexResult? value) => d.SetValue(ResultProperty, value);

    private static void OnResultChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock block)
            return;
        var result = e.NewValue as FarmRegexResult;
        block.Inlines.Clear();
        foreach (var (term, i) in (result?.Terms ?? []).Select((t, i) => (t, i)))
        {
            if (i > 0)
                block.Inlines.Add(new Run(" "));
            block.Inlines.Add(new Run(term.Text)
            {
                Foreground = term.Kind switch
                {
                    FarmTermKind.Want => CraftColors.LogAdded,
                    FarmTermKind.Avoid => CraftColors.LogRemoved,
                    FarmTermKind.Filter => FarmUi.FilterText,
                    _ => FarmUi.RawText,
                },
            });
        }
        AutomationProperties.SetName(block, result?.Text ?? "");
    }
}
