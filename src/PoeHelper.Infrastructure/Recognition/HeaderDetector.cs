namespace PoeHelper.Infrastructure.Recognition;

// Virtual: the top line is missing (tooltip pressed to the top of the screen), the frame edge is used instead.
public sealed record HeaderCandidate(ScreenRect ScreenRect, int Lines, bool Virtual = false);

public readonly record struct LineSegment(int Y, int X0, int X1)
{
    public int Length => X1 - X0;
}

// Finds tooltip headers by the banner frame: thin bright lines across the tooltip above and below
// (a two-line header also has a separator). Line colour varies by rarity, so we look for contrast instead:
// a row clearly brighter than the rows Offset pixels above and below. Sizes are for 4K and scale with frame height.
public sealed class HeaderDetector
{
    private const double BaseHeight = 2160;

    public int LineContrast { get; init; } = 40;

    // A 1-2 px line rendered at 1440p/1080p blends with its neighbours and loses contrast.
    public int ContrastAt(double scale) => (int)Math.Round(LineContrast * Math.Clamp(0.4 + 0.6 * scale, 0.6, 1));
    public int Offset4K { get; init; } = 4;
    public int MinLineLength4K { get; init; } = 300;
    public int MaxGap4K { get; init; } = 8;
    public int LineHeight4K { get; init; } = 53;
    public int EdgeTolerance4K { get; init; } = 24;
    public double MinOverlap { get; init; } = 0.9;

    public List<LineSegment> LastLines { get; private set; } = [];

    public List<LineSegment> LastSegments { get; private set; } = [];

    public bool Parallel { get; init; }

    public List<HeaderCandidate> Detect(BgraImage image, byte[] lum, double? scale = null, bool allowVirtualTop = true)
    {
        var s = scale ?? image.Height / BaseHeight;
        var segments = FindSegments(image.Width, image.Height, lum, s);
        LastSegments = segments;
        LastLines = MergeAdjacentRows(segments, s);
        return PairLines(LastLines, s, allowVirtualTop);
    }

    private List<LineSegment> FindSegments(int width, int height, byte[] lum, double scale)
    {
        var offset = Math.Max(2, (int)Math.Round(Offset4K * scale));
        var minLength = (int)(MinLineLength4K * scale);
        var maxGap = Math.Max(2, (int)(MaxGap4K * scale));
        var contrast = ContrastAt(scale);
        var perRow = new List<LineSegment>?[height];

        void Rows(int from, int to)
        {
            for (var y = from; y < to; y++)
                perRow[y] = FindInRow(y);
        }

        if (Parallel)
            System.Threading.Tasks.Parallel.For(0, (height + BgraImage.RowChunk - 1) / BgraImage.RowChunk,
                c => Rows(c * BgraImage.RowChunk, Math.Min(height, (c + 1) * BgraImage.RowChunk)));
        else
            Rows(0, height);
        return perRow.Where(r => r != null).SelectMany(r => r!).ToList();

        List<LineSegment>? FindInRow(int y)
        {
            List<LineSegment>? segments = null;
            // At the frame edge compare with one side only: the banner may touch the screen edge.
            var aboveRow = (y >= offset ? y - offset : y + offset) * width;
            var belowRow = (y + offset < height ? y + offset : y - offset) * width;
            var row = y * width;

            int runStart = -1, lastHit = -1;
            for (var x = 0; x < width; x++)
            {
                var neighbours = (lum[aboveRow + x] + lum[belowRow + x]) >> 1;
                if (lum[row + x] - neighbours >= contrast)
                {
                    if (runStart < 0 || x - lastHit > maxGap)
                    {
                        if (runStart >= 0 && lastHit - runStart >= minLength)
                            (segments ??= []).Add(new LineSegment(y, runStart, lastHit + 1));
                        runStart = x;
                    }
                    lastHit = x;
                }
            }
            if (runStart >= 0 && lastHit - runStart >= minLength)
                (segments ??= []).Add(new LineSegment(y, runStart, lastHit + 1));
            return segments;
        }
    }

    // A thick line yields segments on adjacent rows: merge them. At lower resolutions a line may also step
    // to the next row; such pieces are joined end to end.
    private List<LineSegment> MergeAdjacentRows(List<LineSegment> segments, double scale)
    {
        var maxDy = Math.Max(2, (int)Math.Round(3 * scale));
        var maxJoin = Math.Max(3, (int)Math.Round(MaxGap4K * 2 * scale));
        var merged = new List<(int Y0, int Y1, int X0, int X1)>();
        foreach (var s in segments)
        {
            var index = merged.FindLastIndex(m => s.Y - m.Y1 <= maxDy && Overlap(m.X0, m.X1, s.X0, s.X1) > 0.8
                || s.Y - m.Y1 <= 1 && s.Y > m.Y0 && Math.Max(s.X0 - m.X1, m.X0 - s.X1) is >= -2 and var gap && gap <= maxJoin);
            if (index >= 0)
            {
                var m = merged[index];
                merged[index] = (m.Y0, s.Y, Math.Min(m.X0, s.X0), Math.Max(m.X1, s.X1));
            }
            else
                merged.Add((s.Y, s.Y, s.X0, s.X1));
        }
        return merged.Select(m => new LineSegment((m.Y0 + m.Y1) / 2, m.X0, m.X1)).ToList();
    }

    // For each top line take the farthest matching bottom line (the separator of a two-line header also matches, but is closer).
    private List<HeaderCandidate> PairLines(List<LineSegment> lines, double scale, bool allowVirtualTop)
    {
        var lineHeight = LineHeight4K * scale;
        var tolerance = EdgeTolerance4K * scale;
        var minDy = lineHeight * 0.75;
        var maxDy = lineHeight * 2.4;

        // A tooltip pressed to the top of the screen may lose its top line: pair lines near the top with a virtual one at the frame edge.
        var tops = lines.Select(l => (Line: l, Virtual: false))
            .Concat(lines.Where(l => allowVirtualTop && l.Y >= minDy && l.Y <= maxDy).Select(l => (Line: l with { Y = 0 }, Virtual: true)));

        var candidates = new List<HeaderCandidate>();
        foreach (var (top, isVirtual) in tops)
        {
            LineSegment? best = null;
            foreach (var bottom in lines)
            {
                var dy = bottom.Y - top.Y;
                if (dy < minDy || dy > maxDy)
                    continue;
                // One edge may be covered (the pin in the top right corner), so one matching edge plus almost full overlap is enough.
                // PoE 2 ornaments shorten the line on both sides; then the centres match.
                var edgeMatch = Math.Abs(bottom.X0 - top.X0) <= tolerance || Math.Abs(bottom.X1 - top.X1) <= tolerance
                                || Math.Abs(bottom.X0 + bottom.X1 - top.X0 - top.X1) <= tolerance * 2;
                if (!edgeMatch || OverlapOfLonger(top, bottom) < MinOverlap)
                    continue;
                if (best == null || bottom.Y > best.Value.Y)
                    best = bottom;
            }
            if (best is not { } b)
                continue;

            var lineCount = Math.Clamp((int)Math.Round((b.Y - top.Y) / lineHeight), 1, 2);
            // Only one edge matched: take the other from the bottom line. Centres or both edges matched: union.
            var leftMatch = Math.Abs(b.X0 - top.X0) <= tolerance;
            var rightMatch = Math.Abs(b.X1 - top.X1) <= tolerance;
            var left = leftMatch || !rightMatch ? Math.Min(top.X0, b.X0) : b.X0;
            var right = rightMatch || !leftMatch ? Math.Max(top.X1, b.X1) : b.X1;
            var rect = ScreenRect.FromEdges(left, top.Y, right, b.Y + 1);
            candidates.Add(new HeaderCandidate(rect, lineCount, isVirtual));
        }

        // Drop top+separator pairs inside top+bottom pairs; a virtual pair is kept only when its bottom line has no real top.
        var real = candidates.Where(c => !c.Virtual).ToList();
        var keptReal = real.Where(c => !real.Any(o => o != c && Contains(o.ScreenRect, c.ScreenRect) && o.ScreenRect.Height > c.ScreenRect.Height));
        var keptVirtual = candidates.Where(c => c.Virtual && !real.Any(r =>
            Math.Abs(r.ScreenRect.Bottom - c.ScreenRect.Bottom) <= 3 && Overlap(r.ScreenRect.Left, r.ScreenRect.Right, c.ScreenRect.Left, c.ScreenRect.Right) > 0.8));
        return keptReal.Concat(keptVirtual).Distinct().ToList();
    }

    private static double OverlapOfLonger(LineSegment a, LineSegment b)
    {
        var inter = Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0);
        return inter <= 0 ? 0 : inter / (double)Math.Max(a.Length, b.Length);
    }

    private static double Overlap(int a0, int a1, int b0, int b1)
    {
        var inter = Math.Min(a1, b1) - Math.Max(a0, b0);
        return inter <= 0 ? 0 : inter / (double)Math.Min(a1 - a0, b1 - b0);
    }

    private static bool Contains(ScreenRect outer, ScreenRect inner) =>
        inner.Left >= outer.Left - 30 && inner.Right <= outer.Right + 30
        && inner.Top >= outer.Top - 4 && inner.Bottom <= outer.Bottom + 4;
}
