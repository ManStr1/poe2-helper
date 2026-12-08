namespace PoeHelper.Collector.Sampling;

internal enum SampleTrigger
{
    Copy,
    Ground,
    Negative,
}

internal sealed record SampleRequest(GameWindow Window, string Game, string? Tag, long TriggerTimestamp);

internal sealed record CopyTiming(double KeyToClipboardMs, bool Advanced);

internal abstract record RecordResult;

internal sealed record FrameMissing : RecordResult;

internal sealed record DuplicateSample : RecordResult;

internal sealed record RecordFailed(string Error) : RecordResult;

internal sealed record SampleSaved(
    SampleMeta Meta,
    string PngPath,
    ItemTextInfo? Info,
    SampleTrigger Trigger,
    double? ModifiersReleasedMs,
    bool AdvancedKey) : RecordResult;
