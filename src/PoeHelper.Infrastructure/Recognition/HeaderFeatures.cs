namespace PoeHelper.Infrastructure.Recognition;

// Tells a header banner from inventory grids, skill panels and the like:
// a banner has a dark even background, single-colour centred text and no vertical lines inside.
public sealed record HeaderFeatures(
    double BrightFraction,
    double CentroidOffset,
    double ColorConsistency,
    int VerticalLines,
    (int R, int G, int B) TextColor,
    double HueConsistency = 0,
    (int R, int G, int B) BrightColor = default)
{
    public static HeaderFeatures Compute(BgraImage image, byte[] lum, ScreenRect area, double scale = 1)
    {
        area = area.Intersect(new ScreenRect(0, 0, image.Width, image.Height));
        var w = image.Width;
        var p = image.Pixels;

        var samples = new List<byte>();
        for (var y = area.Top; y < area.Bottom; y += 3)
            for (var x = area.Left; x < area.Right; x += 3)
                samples.Add(lum[y * w + x]);
        samples.Sort();
        var background = samples.Count == 0 ? 0 : samples[samples.Count / 2];
        var threshold = Math.Max(80, background + 45);

        long count = 0, sumX = 0;
        var colors = new List<(int R, int G, int B)>();
        var lums = new List<byte>();
        for (var y = area.Top; y < area.Bottom; y++)
            for (var x = area.Left; x < area.Right; x++)
            {
                if (lum[y * w + x] < threshold)
                    continue;
                count++;
                sumX += x;
                if ((count & 3) == 0)
                {
                    var i = (y * w + x) * 4;
                    colors.Add((p[i + 2], p[i + 1], p[i]));
                    lums.Add(lum[y * w + x]);
                }
            }

        var total = Math.Max(1, area.Width * area.Height);
        var centroidOffset = count == 0 ? 1 : Math.Abs(sumX / (double)count - (area.Left + area.Width / 2.0)) / area.Width;

        var textColor = colors.Count == 0
            ? (0, 0, 0)
            : (Median(colors.Select(c => c.R)), Median(colors.Select(c => c.G)), Median(colors.Select(c => c.B)));
        var consistent = colors.Count(c => Distance(c, textColor) < 70);
        var consistency = colors.Count == 0 ? 0 : consistent / (double)colors.Count;

        // At lower resolutions letters are thinner and blend with the background: text colour comes from the brightest fifth,
        // uniformity from hue rather than brightness.
        var brightColor = textColor;
        var hueConsistency = 0.0;
        if (colors.Count > 0)
        {
            var top = Enumerable.Range(0, colors.Count).OrderByDescending(i => lums[i]).Take(Math.Max(1, colors.Count / 5))
                .Select(i => colors[i]).ToList();
            brightColor = (Median(top.Select(c => c.R)), Median(top.Select(c => c.G)), Median(top.Select(c => c.B)));
            var hue = Hue(brightColor);
            hueConsistency = colors.Count(c => Distance(Hue(c), hue) < 60) / (double)colors.Count;
        }

        return new HeaderFeatures(count / (double)total, centroidOffset, consistency, CountVerticalLines(lum, w, area, scale), textColor,
            hueConsistency, brightColor);
    }

    private static int CountVerticalLines(byte[] lum, int width, ScreenRect area, double scale)
    {
        const int contrast = 35;
        // Neighbour 3 px away at 4K: at 1080p icon frames are thinner and a 3 px step skips them.
        var d = Math.Clamp((int)Math.Round(3 * scale), 1, 3);
        var lines = 0;
        for (var x = area.Left + d; x < area.Right - d; x++)
        {
            var hits = 0;
            for (var y = area.Top; y < area.Bottom; y++)
            {
                var row = y * width;
                int c = lum[row + x], l = lum[row + x - d], r = lum[row + x + d];
                if (Math.Abs(c - l) >= contrast && Math.Abs(c - r) >= contrast)
                    hits++;
            }
            if (hits >= area.Height * 0.85)
            {
                lines++;
                x += d; // a thick line counts once
            }
        }
        return lines;
    }

    private static (int R, int G, int B) Hue((int R, int G, int B) c)
    {
        var max = Math.Max(1, Math.Max(c.R, Math.Max(c.G, c.B)));
        return (c.R * 255 / max, c.G * 255 / max, c.B * 255 / max);
    }

    private static int Median(IEnumerable<int> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        return sorted[sorted.Count / 2];
    }

    private static double Distance((int R, int G, int B) a, (int R, int G, int B) b)
    {
        var dr = a.R - b.R;
        var dg = a.G - b.G;
        var db = a.B - b.B;
        return Math.Sqrt(dr * dr + dg * dg + db * db);
    }
}
