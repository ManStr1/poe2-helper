using System.Text.Json.Serialization;

namespace PoeHelper.Collector.Corpus;

internal sealed class SampleMeta
{
    public const string KindItem = "item";
    public const string KindNegative = "negative";
    public const string LabelOcr = "ocr";
    public const string LabelNone = "none";

    public string Id { get; set; } = "";
    public string Game { get; set; } = "";
    public string Kind { get; set; } = KindItem;
    public string? Tag { get; set; }

    public string? ItemClass { get; set; }
    public string? Rarity { get; set; }
    public string[] Header { get; set; } = [];
    public bool Unidentified { get; set; }
    public bool Corrupted { get; set; }
    public string[] Influences { get; set; } = [];
    public bool AdvancedText { get; set; }

    // null: labels come from the clipboard text. Ground items are never copied by the game,
    // so their labels are recognized ("ocr") or missing ("none") and need a manual check.
    public string? LabelSource { get; set; }

    public int CursorX { get; set; }
    public int CursorY { get; set; }
    public int FrameWidth { get; set; }
    public int FrameHeight { get; set; }
    public int WindowLeft { get; set; }
    public int WindowTop { get; set; }
    public string? WindowTitle { get; set; }
    public string? ExePath { get; set; }

    public double? KeyToClipboardMs { get; set; }
    public double? TriggerToFrameMs { get; set; }
    public double? PngSaveMs { get; set; }

    // The main frame is taken while Ctrl+Alt is held (advanced tooltip); the *_noalt.png frame is the same
    // tooltip after the keys are released, as the hover mode sees it.
    public bool NoAltFrame { get; set; }
    public double? ModifiersReleasedMs { get; set; }

    public DateTime CapturedAtUtc { get; set; }
    public string CollectorVersion { get; set; } = "";

    [JsonIgnore]
    public string? BasePath { get; set; }

    [JsonIgnore]
    public bool IsGround => LabelSource is LabelOcr or LabelNone;

    [JsonIgnore]
    public bool IsItem => Kind == KindItem;
}
