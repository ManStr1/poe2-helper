using System.Windows;

namespace PoeHelper.App.Overlays;

public enum PlatePosition
{
    Tooltip,
    SideLeft,
    SideRight,
    Cursor,
    TopCenter,
}

// Where the plate goes, in physical screen pixels: by the tooltip header (anchor), by the cursor or atop the game window.
public static class PlatePlacement
{
    public static (int X, int Y) Position(PlatePosition position, ScreenRect anchor, ScreenRect bounds, int width, int height, DpiScale dpi)
    {
        var gap = (int)(6 * dpi.DpiScaleY);

        int x, y;
        switch (position)
        {
            case PlatePosition.Cursor:
                {
                    Native.GetCursorPos(out var cursor);
                    var offset = (int)(22 * dpi.DpiScaleY);
                    x = cursor.X + offset + width <= bounds.Right ? cursor.X + offset : cursor.X - offset - width;
                    y = cursor.Y + offset + height <= bounds.Bottom ? cursor.Y + offset : cursor.Y - offset - height;
                    break;
                }
            case PlatePosition.SideLeft:
            case PlatePosition.SideRight:
                {
                    var left = anchor.Left - gap - width;
                    var right = anchor.Right + gap;
                    var fitsLeft = left >= bounds.Left;
                    var fitsRight = right + width <= bounds.Right;
                    x = position == PlatePosition.SideLeft
                        ? fitsLeft || !fitsRight ? left : right
                        : fitsRight || !fitsLeft ? right : left;
                    y = anchor.Top;
                    break;
                }
            case PlatePosition.TopCenter:
                x = bounds.Left + (bounds.Right - bounds.Left - width) / 2;
                y = bounds.Top + (bounds.Bottom - bounds.Top) * 6 / 100;
                break;
            default:
                if (anchor.Top - height - gap >= bounds.Top)
                {
                    x = anchor.Left + (anchor.Width - width) / 2;
                    y = anchor.Top - height - gap;
                }
                else
                {
                    y = anchor.Top;
                    x = anchor.Right + gap + width <= bounds.Right ? anchor.Right + gap : anchor.Left - gap - width;
                }
                break;
        }
        x = Math.Clamp(x, bounds.Left, Math.Max(bounds.Left, bounds.Right - width));
        y = Math.Clamp(y, bounds.Top, Math.Max(bounds.Top, bounds.Bottom - height));
        return (x, y);
    }
}
