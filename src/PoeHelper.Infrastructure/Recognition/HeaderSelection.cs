namespace PoeHelper.Infrastructure.Recognition;

public static class HeaderSelection
{
    public static T? Nearest<T>(IReadOnlyList<T> candidates, Func<T, ScreenRect> rect, int cursorX, int cursorY, double scale)
    {
        var rects = candidates.Select(rect).ToList();
        var main = candidates.Where((_, i) => !IsAttachedTooltip(rects[i], rects, scale)).ToList();
        if (main.Count == 0)
            main = candidates.ToList();
        return main.Count == 0 ? default : main.MinBy(c => rect(c).DistanceTo(cursorX, cursorY));
    }

    // PoE 2: an item with a rune or soul core shows a small socketable tooltip to the right (one-line currency-coloured header),
    // at 4K ~92 px right of the main tooltip and ~140 px below its header. It can be closer to the cursor than the item.
    public static bool IsAttachedTooltip(ScreenRect candidate, IReadOnlyList<ScreenRect> all, double scale)
    {
        if (candidate.Height > 80 * scale)
            return false;
        foreach (var other in all)
        {
            if (other == candidate)
                continue;
            var gap = candidate.Left - other.Right;
            var below = candidate.Top - other.Top;
            if (Math.Abs(gap - 92 * scale) <= 24 * scale && below >= 100 * scale && below <= 180 * scale)
                return true;
        }
        return false;
    }
}
