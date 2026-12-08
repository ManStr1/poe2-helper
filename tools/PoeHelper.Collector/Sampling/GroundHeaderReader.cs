namespace PoeHelper.Collector.Sampling;

// The game does not copy ground items to the clipboard, so their labels come from the app's recognizer.
internal sealed class GroundHeaderReader
{
    private TooltipReader? _reader;
    private bool _unavailable;

    public async Task<TooltipHeader?> ReadAsync(CapturedFrame frame, int cursorX, int cursorY)
    {
        if (_reader == null && !_unavailable)
        {
            var ocr = HeaderOcr.TryCreate("en-US");
            _unavailable = ocr == null;
            if (ocr != null)
                _reader = new TooltipReader(ocr);
        }
        return _reader == null ? null : await _reader.ReadAsync(frame.Bitmap, cursorX, cursorY, new ReadTimings());
    }
}
