using System.Diagnostics;
using PoeHelper.Application.Ports;

namespace PoeHelper.Application.Pricing;

internal sealed class HoverStats
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(10);

    private readonly List<double> _grab = [], _read = [];
    private long _since = Stopwatch.GetTimestamp();
    private int _cached;

    public bool Due => Stopwatch.GetElapsedTime(_since) > Window && _read.Count > 0;

    // Time without the game in front does not count towards the frame rate.
    public void Idle()
    {
        if (_read.Count == 0)
            _since = Stopwatch.GetTimestamp();
    }

    public void Add(ReadTiming timing, bool cached)
    {
        _grab.Add(timing.GrabMs);
        _read.Add(timing.ReadMs);
        if (cached)
            _cached++;
    }

    public string Summary()
    {
        var seconds = Stopwatch.GetElapsedTime(_since).TotalSeconds;
        return $"{_read.Count / seconds:0.0} frames/s; frame (wait+copy) {Median(_grab):0.0} ms; " +
               $"read median {Median(_read):0.0} ms, max {_read.Max():0.0} ms; OCR cache hits {_cached}/{_read.Count}";
    }

    public void Reset()
    {
        _grab.Clear();
        _read.Clear();
        _cached = 0;
        _since = Stopwatch.GetTimestamp();
    }

    private static double Median(List<double> v) => v.Count == 0 ? 0 : v.Order().ElementAt(v.Count / 2);
}
