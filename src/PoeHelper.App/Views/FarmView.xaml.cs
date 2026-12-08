using System.Windows;
using System.Windows.Controls;

namespace PoeHelper.App.Views;

public partial class FarmView
{
    private const double MinModListHeight = 360;

    public FarmView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e) => (DataContext as FarmViewModel)?.OnShown();

    private void OnPresetSelected(object sender, SelectionChangedEventArgs e)
    {
        if (FarmPresetList.SelectedItem is { } item)
            FarmPresetList.ScrollIntoView(item);
    }

    private void OnFarmLayoutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        FarmPresetColumn.Width = new GridLength(FarmRoot.ActualWidth < 1000 ? 225 : 250);
        FitFarmRight();
        var narrow = FarmRoot.ActualWidth - FarmPresetColumn.Width.Value < 700;
        DockPanel.SetDock(FarmPartButtons, narrow ? Dock.Bottom : Dock.Right);
        FarmPartButtons.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        FarmPartButtons.Margin = new Thickness(0, narrow ? 4 : 0, 0, 0);
        DockPanel.SetDock(FarmRegexTitle, narrow ? Dock.Top : Dock.Left);
        FarmRegexButtons.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        FarmRegexButtons.Margin = new Thickness(narrow ? -12 : 0, narrow ? 4 : 0, 0, 0);
    }

    private void OnFarmBlockSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.HeightChanged)
            FitFarmRight();
    }

    // The mod lists keep a usable height: a short window scrolls the whole right side instead.
    private void FitFarmRight()
    {
        static double Outer(FrameworkElement e) => e.IsVisible ? e.ActualHeight + e.Margin.Top + e.Margin.Bottom : 0;
        var height = Math.Max(FarmRoot.ActualHeight, Outer(FarmPartStrip) + Outer(FarmSettings) + Outer(FarmBottom) + MinModListHeight);
        if (Math.Abs(FarmRight.Height - height) > 0.5 || double.IsNaN(FarmRight.Height))
            FarmRight.Height = height;
    }

    private void OnFarmTablesSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged)
            return;
        var stacked = FarmTables.ActualWidth is > 0 and < 860;
        var star = new GridLength(1, GridUnitType.Star);
        FarmTables.ColumnDefinitions[1].Width = stacked ? new GridLength(0) : new GridLength(10);
        FarmTables.ColumnDefinitions[2].Width = stacked ? new GridLength(0) : star;
        FarmTables.RowDefinitions[1].Height = stacked ? new GridLength(10) : new GridLength(0);
        FarmTables.RowDefinitions[2].Height = stacked ? star : new GridLength(0);
        Grid.SetColumnSpan(FarmPrefixFrame, stacked ? 3 : 1);
        Grid.SetColumn(FarmSuffixFrame, stacked ? 0 : 2);
        Grid.SetColumnSpan(FarmSuffixFrame, stacked ? 3 : 1);
        Grid.SetRow(FarmSuffixFrame, stacked ? 2 : 0);
    }
}
