using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PoeHelper.App.Controls;

public sealed record TextPart(string Text, ImageSource? Icon = null)
{
    public static implicit operator TextPart(string text) => new(text);
}

// TextBlock built from parts with inline icons sized to the font and centred on the line.
public static class RichText
{
    public static readonly DependencyProperty PartsProperty = DependencyProperty.RegisterAttached(
        "Parts", typeof(IReadOnlyList<TextPart>), typeof(RichText), new PropertyMetadata(null, OnPartsChanged));

    public static IReadOnlyList<TextPart>? GetParts(TextBlock block) => (IReadOnlyList<TextPart>?)block.GetValue(PartsProperty);

    public static void SetParts(TextBlock block, IReadOnlyList<TextPart>? parts) => block.SetValue(PartsProperty, parts);

    public static void Set(TextBlock block, IReadOnlyList<TextPart> parts) => SetParts(block, parts);

    private static void OnPartsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var block = (TextBlock)d;
        block.Inlines.Clear();
        if (e.NewValue is not IReadOnlyList<TextPart> parts)
            return;
        var size = Math.Round(block.FontSize * 1.3);
        foreach (var part in parts)
        {
            if (part.Icon == null)
            {
                block.Inlines.Add(new Run(part.Text));
                continue;
            }
            var image = new Image { Source = part.Icon, Width = size, Height = size, Margin = new Thickness(3, 0, 2, 0) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            block.Inlines.Add(new InlineUIContainer(image) { BaselineAlignment = BaselineAlignment.Center });
        }
    }
}
