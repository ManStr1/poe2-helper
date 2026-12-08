using System.Windows;
using System.Windows.Controls;

namespace PoeHelper.App.Controls;

public sealed class FarmRowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ModTemplate { get; set; }
    public DataTemplate? HeaderTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container) =>
        item is FarmGroupHeader ? HeaderTemplate : ModTemplate;
}
