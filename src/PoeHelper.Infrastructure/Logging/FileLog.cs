using System.Text;

namespace PoeHelper.Infrastructure.Logging;

// One log file a day. The file may be held by an editor or an antivirus: lines that fail to write are kept
// and go out with the next successful write; logging never throws.
public sealed class FileLog(string directory)
{
    private const int MaxPending = 64 * 1024;

    private readonly object _lock = new();
    private readonly StringBuilder _pending = new();

    public string Directory => directory;

    // Raised on the writing thread.
    public event Action<string>? Written;

    public void Write(string level, string message)
    {
        var line = $"{DateTime.Now:HH:mm:ss.fff} {level} {message}";
        lock (_lock)
        {
            _pending.Append(line).Append(Environment.NewLine);
            for (var attempt = 0; attempt < 3 && _pending.Length > 0; attempt++)
                TryFlush();
            if (_pending.Length > MaxPending)
                _pending.Clear();
        }
        Written?.Invoke(line);
    }

    private void TryFlush()
    {
        try
        {
            System.IO.Directory.CreateDirectory(directory);
            using var stream = new FileStream(Path.Combine(directory, $"poe-helper-{DateTime.Now:yyyyMMdd}.log"),
                FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            stream.Write(Encoding.UTF8.GetBytes(_pending.ToString()));
            _pending.Clear();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Thread.Sleep(5);
        }
    }
}
