using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static PoeHelper.App.Overlays.PlateStyles;

namespace PoeHelper.App.Overlays;

// Fills the plate: a price, a farm verdict or a short note.
public sealed class PlateContent(PriceOverlay plate)
{
    private static TextBlock Text(string text, double size, Color color, bool bold) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = new SolidColorBrush(color),
        VerticalAlignment = VerticalAlignment.Center,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
    };

    public void Price(PriceView view, string mode, Func<string, ImageSource?> icon)
    {
        var style = PlateStyles.ByTier[view.Tier];
        var k = plate.Scale;
        var size = style.FontSize * k;
        plate.VerdictPanel.Visibility = Visibility.Collapsed;
        plate.PriceRow.Visibility = Visibility.Visible;
        plate.DetailText.Visibility = Visibility.Visible;
        plate.Root.Background = new SolidColorBrush(style.Background);
        plate.Root.BorderBrush = new SolidColorBrush(style.Border);
        plate.Root.BorderThickness = new Thickness(Math.Max(1, Math.Round(style.BorderThickness * k)));
        plate.Root.CornerRadius = new CornerRadius(4 * k);
        plate.Root.Padding = new Thickness(10 * k, 5 * k, 10 * k, 5 * k);
        plate.Root.MaxWidth = 560 * k * Math.Max(1, plate.NameScale);

        plate.Amounts.Children.Clear();
        for (var i = 0; i < view.Parts.Count; i++)
        {
            if (i > 0)
                plate.Amounts.Children.Add(Text(" – ", size * 0.8, style.Amount, bold: false));
            var part = view.Parts[i];
            plate.Amounts.Children.Add(Text(part.Amount, size, style.Amount, bold: view.Tier != PriceTier.Cheap));
            if (icon(part.Unit) is { } image)
                plate.Amounts.Children.Add(new Image
                {
                    Source = image,
                    Width = size * 1.15,
                    Height = size * 1.15,
                    Margin = new Thickness(3 * k, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                });
            else
                plate.Amounts.Children.Add(Text(" " + part.Symbol, size * 0.75, style.Amount, bold: false));
        }
        plate.Amounts.Visibility = view.Parts.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        plate.Amounts.Opacity = view.LowData ? 0.6 : 1;
        plate.LowDataText.Visibility = view.LowData ? Visibility.Visible : Visibility.Collapsed;
        plate.LowDataText.FontSize = 11 * k;
        plate.LowDataText.Margin = new Thickness(8 * k, 0, 0, 0);
        plate.LowDataText.Foreground = new SolidColorBrush(style.Light ? WarnOnLight : WarnOnDark);
        if (view.Trend is { } trend)
        {
            plate.TrendText.Text = $"{(trend > 0 ? "▲" : "▼")} {Math.Abs(trend):0}%";
            plate.TrendText.FontSize = Math.Max(11, size * 0.55);
            plate.TrendText.Margin = new Thickness(8 * k, 0, 0, 0);
            plate.TrendText.Foreground = new SolidColorBrush(trend > 0 ? (style.Light ? UpOnLight : UpOnDark) : (style.Light ? DownOnLight : DownOnDark));
            plate.TrendText.Visibility = Visibility.Visible;
        }
        else
            plate.TrendText.Visibility = Visibility.Collapsed;
        plate.DetailText.Text = view.Detail;
        plate.DetailText.FontSize = style.DetailSize * k * plate.NameScale;
        plate.DetailText.Foreground = new SolidColorBrush(style.Detail);
        plate.ModeText.Text = mode;
        plate.ModeText.Foreground = new SolidColorBrush(style.Mode);
        plate.ModeText.FontSize = 11 * k;
        plate.ModeText.Margin = new Thickness(10 * k, 0, 0, 0);
        plate.ModeText.Visibility = mode.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public void Verdict(FarmVerdict v, string preset)
    {
        var k = plate.Scale;
        var text = 13 * k * plate.NameScale;
        var accent = v.Best == null ? VerdictNone : v.Ok ? VerdictOk : VerdictBad;
        plate.Root.Background = new SolidColorBrush(DarkBackground);
        plate.Root.BorderBrush = new SolidColorBrush(accent);
        plate.Root.BorderThickness = new Thickness(Math.Max(1, Math.Round(2 * k)));
        plate.Root.CornerRadius = new CornerRadius(4 * k);
        plate.Root.Padding = new Thickness(10 * k, 6 * k, 10 * k, 7 * k);
        plate.Root.MaxWidth = 560 * k * Math.Max(1, plate.NameScale);
        plate.PriceRow.Visibility = Visibility.Collapsed;
        plate.DetailText.Visibility = Visibility.Collapsed;
        plate.VerdictPanel.Visibility = Visibility.Visible;
        plate.VerdictPanel.Children.Clear();

        var item = v.Item == FarmItemKind.Waystone ? Strings.Plate_ItemWaystone : Strings.Plate_ItemTablet;
        var title = v.Best == null ? UiText.Format(Strings.Plate_NoPartFor, item) : v.Ok ? Strings.Plate_Fits : Strings.Plate_DoesNotFit;
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(Text(title, (v.Best == null ? 15 : 19) * k, accent, bold: true));
        head.Children.Add(new TextBlock
        {
            Text = UiText.Format(Strings.Plate_FarmTitle, preset),
            FontSize = 11 * k,
            Foreground = new SolidColorBrush(ModeOnDark),
            Margin = new Thickness(10 * k, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        plate.VerdictPanel.Children.Add(head);

        TextBlock Line(string s, Color color, double size, double top = 0) => new()
        {
            Text = s,
            FontSize = size,
            Foreground = new SolidColorBrush(color),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, top, 0, 0),
        };

        if (v.Best is { } best && (v.Parts.Count > 1 || !best.Ok))
            plate.VerdictPanel.Children.Add(Line(v.Parts.Count > 1 && !best.Ok ? UiText.Format(Strings.Plate_Closest, best.Part.Label.Text()) : best.Part.Label.Text(),
                VerdictMuted, 11.5 * k * plate.NameScale, 1 * k));
        foreach (var p in v.Best?.Problems ?? [])
            plate.VerdictPanel.Children.Add(Line("• " + p.Text(), VerdictProblem, text, 2 * k));

        if (v.Mods.Count > 0)
        {
            var first = true;
            foreach (var m in v.Mods)
            {
                var (mark, color) = m.Mark switch
                {
                    FarmModMark.Want => ("✓ ", VerdictOk),
                    FarmModMark.Avoid => ("⊘ ", VerdictBad),
                    FarmModMark.Unknown => ("? ", VerdictMuted),
                    _ => ("· ", VerdictText),
                };
                var line = Line(mark + m.Text, color, text, first ? 6 * k : 1 * k);
                if (m.Mark is FarmModMark.Want or FarmModMark.Avoid)
                    line.FontWeight = FontWeights.SemiBold;
                plate.VerdictPanel.Children.Add(line);
                first = false;
            }
        }
        else if (v.Unidentified)
            plate.VerdictPanel.Children.Add(Line(Strings.Plate_Unidentified, VerdictMuted, text, 4 * k));
    }

    public void Note(string title, string detail)
    {
        var k = plate.Scale;
        plate.Root.Background = new SolidColorBrush(DarkBackground);
        plate.Root.BorderBrush = new SolidColorBrush(Color.FromRgb(0x5A, 0x5A, 0x5A));
        plate.Root.BorderThickness = new Thickness(Math.Max(1, Math.Round(k)));
        plate.Root.CornerRadius = new CornerRadius(4 * k);
        plate.Root.Padding = new Thickness(10 * k, 5 * k, 10 * k, 6 * k);
        plate.Root.MaxWidth = 560 * k * Math.Max(1, plate.NameScale);
        plate.PriceRow.Visibility = Visibility.Collapsed;
        plate.DetailText.Visibility = Visibility.Collapsed;
        plate.VerdictPanel.Visibility = Visibility.Visible;
        plate.VerdictPanel.Children.Clear();
        plate.VerdictPanel.Children.Add(Text(title, 15 * k, VerdictOk, bold: true));
        if (detail.Length > 0)
            plate.VerdictPanel.Children.Add(new TextBlock
            {
                Text = detail,
                FontSize = 13 * k * plate.NameScale,
                Foreground = new SolidColorBrush(VerdictText),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1 * k, 0, 0),
            });
    }
}
