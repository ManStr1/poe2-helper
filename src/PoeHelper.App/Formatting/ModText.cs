using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PoeHelper.App.Formatting;

// The rolled value is bold in the category colour, the tier range "(6-10)" is dimmed.
public static class ModText
{
    private static readonly Brush RangeBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF)));

    public static readonly DependencyProperty LinesProperty = DependencyProperty.RegisterAttached(
        "Lines", typeof(IReadOnlyList<string>), typeof(ModText), new PropertyMetadata(null, Rebuild));

    public static readonly DependencyProperty ValueBrushProperty = DependencyProperty.RegisterAttached(
        "ValueBrush", typeof(Brush), typeof(ModText), new PropertyMetadata(null, Rebuild));

    public static IReadOnlyList<string>? GetLines(DependencyObject d) => (IReadOnlyList<string>?)d.GetValue(LinesProperty);
    public static void SetLines(DependencyObject d, IReadOnlyList<string>? value) => d.SetValue(LinesProperty, value);
    public static Brush? GetValueBrush(DependencyObject d) => (Brush?)d.GetValue(ValueBrushProperty);
    public static void SetValueBrush(DependencyObject d, Brush? value) => d.SetValue(ValueBrushProperty, value);

    private static void Rebuild(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock block)
            return;
        block.Inlines.Clear();
        var lines = GetLines(block);
        if (lines == null)
            return;
        var valueBrush = GetValueBrush(block);
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
                block.Inlines.Add(new LineBreak());
            foreach (var (text, part) in ModLook.Split(lines[i]))
            {
                var run = new Run(text);
                if (part == ModTextPart.Value)
                {
                    run.FontWeight = FontWeights.SemiBold;
                    if (valueBrush != null)
                        run.Foreground = valueBrush;
                }
                else if (part == ModTextPart.Range)
                    run.Foreground = RangeBrush;
                block.Inlines.Add(run);
            }
        }
    }

    private static Brush Freeze(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
