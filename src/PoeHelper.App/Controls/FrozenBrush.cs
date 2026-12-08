using System.Windows.Media;

namespace PoeHelper.App.Controls;

public static class FrozenBrush
{
    public static Brush Of(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
