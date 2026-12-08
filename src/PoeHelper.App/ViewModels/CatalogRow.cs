using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;

namespace PoeHelper.App.ViewModels;

public sealed record CatalogCategory(string? Type, string Label, int Count);

public sealed class CatalogRow : INotifyPropertyChanged
{
    private const int IconDecodeHeight = 64;

    private ImageSource? _icon;
    private bool _iconRequested;

    public event PropertyChangedEventHandler? PropertyChanged;

    public required string Type { get; init; }
    public string? IconUrl { get; init; }
    internal IconCache? Icons { get; init; }
    internal Dispatcher? Dispatcher { get; init; }

    // Loaded when the row is first shown (the binding reads it), once per address, already downscaled.
    public ImageSource? Icon
    {
        get
        {
            if (_icon == null && !_iconRequested && IconUrl != null && Icons != null)
            {
                _iconRequested = true;
                _icon = Icons.GetWeb(IconUrl, IconDecodeHeight, image => Dispatcher?.BeginInvoke(() =>
                {
                    _icon = image;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
                }));
            }
            return _icon;
        }
    }

    public required string Name { get; init; }
    public required string Detail { get; init; }
    public required double Value { get; init; }
    public required string Amount { get; init; }
    public ImageSource? CurrencyIcon { get; init; }
    public string CurrencyText { get; init; } = "";
    public double PriceOpacity { get; init; } = 1;
    public string TrendText { get; init; } = "";
    public Brush? TrendBrush { get; init; }
    public double ChangeSort { get; init; }
    public string DataText { get; init; } = "";
    public Brush? DataBrush { get; init; }
    public double Liquidity { get; init; }
}
