using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace PoeHelper.Collector.Sampling;

internal sealed class SampleRecorder : IDisposable
{
    private static readonly TimeSpan FrameTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromSeconds(15);
    private static readonly string Version = typeof(SampleRecorder).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    private readonly CorpusStore _store;
    private readonly WindowCapture _capture = new();
    private readonly GroundHeaderReader _groundReader = new();
    private readonly NoAltFrameGrabber _noAlt;
    private bool _busy;
    private string? _lastText;
    private long _lastTimestamp;

    public SampleRecorder(CorpusStore store)
    {
        _store = store;
        _noAlt = new NoAltFrameGrabber(_capture, FrameTimeout);
    }

    public SampleMeta? Last { get; private set; }
    public bool IsCaptureActive => _capture.IsActive;

    // Keeps the capture session on the game window so a sample does not wait for the session to start.
    public void KeepSession(GameWindow window) => _capture.Start(window.Hwnd);

    public Task<RecordResult?> RecordCopiedAsync(SampleRequest request, CopyTiming? copy) => RunAsync(request, async grab =>
    {
        var text = ReadClipboardText();
        if (text == null || !ItemTextInfo.LooksLikeItem(text))
        {
            (await grab)?.Dispose();
            return null;
        }
        if (IsDuplicate(text))
        {
            (await grab)?.Dispose();
            return new DuplicateSample();
        }
        return await SaveAsync(grab, request, SampleTrigger.Copy, text, copy);
    });

    public Task<RecordResult?> RecordGroundAsync(SampleRequest request) =>
        RunAsync(request, grab => SaveAsync(grab, request, SampleTrigger.Ground, null, null));

    public Task<RecordResult?> RecordNegativeAsync(SampleRequest request) =>
        RunAsync(request, grab => SaveAsync(grab, request, SampleTrigger.Negative, null, null));

    public SampleMeta? RejectLast()
    {
        if (Last is not { } last)
            return null;
        _store.Reject(last);
        Last = null;
        _lastText = null;
        return last;
    }

    public void Dispose() => _capture.Dispose();

    // The frame is requested before the clipboard is read, while the tooltip is surely on screen.
    private async Task<RecordResult?> RunAsync(SampleRequest request, Func<Task<CapturedFrame?>, Task<RecordResult?>> record)
    {
        if (_busy)
            return null;

        _busy = true;
        try
        {
            _capture.Start(request.Window.Hwnd);
            return await record(_capture.GrabAsync(FrameTimeout));
        }
        catch (Exception ex)
        {
            return new RecordFailed(ex.Message);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task<RecordResult?> SaveAsync(Task<CapturedFrame?> grab, SampleRequest request, SampleTrigger trigger,
        string? text, CopyTiming? copy)
    {
        Native.GetCursorPos(out var cursor);
        using var frame = await grab;
        if (frame == null)
            return new FrameMissing();

        var (noAlt, releasedMs) = trigger == SampleTrigger.Copy
            ? await _noAlt.GrabAsync(cursor, request.TriggerTimestamp)
            : (null, null);
        using var noAltFrame = noAlt;

        var bounds = request.Window.Bounds;
        var info = text == null ? null : ItemTextInfo.Parse(text);
        var ground = trigger == SampleTrigger.Ground
            ? await _groundReader.ReadAsync(frame, cursor.X - bounds.Left, cursor.Y - bounds.Top)
            : null;
        var meta = new SampleMeta
        {
            Game = request.Game,
            Kind = trigger == SampleTrigger.Negative ? SampleMeta.KindNegative : SampleMeta.KindItem,
            Tag = string.IsNullOrEmpty(request.Tag) ? null : request.Tag,
            ItemClass = info?.ItemClass,
            Rarity = info?.Rarity ?? ground?.Rarity,
            Header = info?.Header ?? ground?.Lines ?? [],
            LabelSource = trigger != SampleTrigger.Ground ? null : ground == null ? SampleMeta.LabelNone : SampleMeta.LabelOcr,
            Unidentified = info?.Unidentified ?? false,
            Corrupted = info?.Corrupted ?? false,
            Influences = info?.Influences ?? [],
            AdvancedText = info?.Advanced ?? false,
            CursorX = cursor.X - bounds.Left,
            CursorY = cursor.Y - bounds.Top,
            FrameWidth = frame.Width,
            FrameHeight = frame.Height,
            WindowLeft = bounds.Left,
            WindowTop = bounds.Top,
            WindowTitle = request.Window.Title,
            ExePath = request.Window.ExePath,
            KeyToClipboardMs = copy?.KeyToClipboardMs,
            TriggerToFrameMs = Math.Round(Stopwatch.GetElapsedTime(request.TriggerTimestamp, frame.Qpc).TotalMilliseconds, 1),
            NoAltFrame = noAltFrame != null,
            ModifiersReleasedMs = releasedMs,
            CapturedAtUtc = DateTime.UtcNow,
            CollectorVersion = Version,
        };

        var category = info?.Slug ?? (trigger == SampleTrigger.Ground
            ? "ground-" + (ground?.Rarity.ToLowerInvariant() ?? "unlabeled")
            : SampleMeta.KindNegative);
        var pngPath = await _store.SaveAsync(meta, frame, noAltFrame, text, category);
        Last = meta;
        _lastText = text;
        _lastTimestamp = Stopwatch.GetTimestamp();
        return new SampleSaved(meta, pngPath, info, trigger, releasedMs, copy?.Advanced ?? true);
    }

    // Same text at the same spot shortly after the previous sample is most likely a double press.
    private bool IsDuplicate(string text)
    {
        if (Last == null || _lastText != text || Stopwatch.GetElapsedTime(_lastTimestamp) > DuplicateWindow)
            return false;

        Native.GetCursorPos(out var cursor);
        return NoAltFrameGrabber.IsNear(cursor, Last.WindowLeft + Last.CursorX, Last.WindowTop + Last.CursorY);
    }

    private static string? ReadClipboardText()
    {
        // The game process may still hold the clipboard.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (COMException)
            {
                Thread.Sleep(5);
            }
        }
        return null;
    }
}
