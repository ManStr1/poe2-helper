using System.Windows.Controls;

namespace PoeHelper.App.Views;

public partial class DebugView
{
    public DebugView() => InitializeComponent();

    private void OnLogChanged(object sender, TextChangedEventArgs e) => LogBox.ScrollToEnd();
}
