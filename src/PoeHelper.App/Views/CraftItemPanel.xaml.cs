using System.Windows;
using System.Windows.Input;

namespace PoeHelper.App.Views;

public partial class CraftItemPanel
{
    public CraftItemPanel() => InitializeComponent();

    // A ladder to highlight in the catalog; null clears it.
    public event Action<CraftModRow, string?>? ModHovered;

    public event Action<CraftModRow>? ModClicked;

    private void OnModEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CraftModRow { Ladder: { } ladder } row })
            ModHovered?.Invoke(row, ladder);
    }

    private void OnModLeave(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CraftModRow row })
            ModHovered?.Invoke(row, null);
    }

    private void OnModClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CraftModRow row })
            ModClicked?.Invoke(row);
    }
}
