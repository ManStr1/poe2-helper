using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace PoeHelper.App.Controls;

// DataGrid for large lists (10 000+ price rows) with lightweight UI Automation. When any UI Automation client
// is running (narrator, assistants, display utilities), the stock DataGridAutomationPeer updates every row and cell
// peer while scrolling, ~10 ms per row. The plain element peer keeps the grid accessible through the visual tree.
public sealed class LightDataGrid : DataGrid
{
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
