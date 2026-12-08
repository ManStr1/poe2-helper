namespace PoeHelper.Domain.Common;

public readonly record struct ScreenRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;
    public int Bottom => Top + Height;

    public static ScreenRect FromEdges(int left, int top, int right, int bottom) => new(left, top, right - left, bottom - top);

    public ScreenRect Intersect(ScreenRect other) => FromEdges(
        Math.Max(Left, other.Left), Math.Max(Top, other.Top),
        Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));

    public ScreenRect Offset(int dx, int dy) => this with { Left = Left + dx, Top = Top + dy };

    public double DistanceTo(int x, int y)
    {
        var dx = Math.Max(Math.Max(Left - x, 0), x - Right);
        var dy = Math.Max(Math.Max(Top - y, 0), y - Bottom);
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public override string ToString() => $"{Left},{Top} {Width}x{Height}";
}
