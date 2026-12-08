using PoeHelper.Infrastructure.Logging;

namespace PoeHelper.App.Services;

// The log file shared by ILogger and the parts of the window that still log directly.
internal static class AppLog
{
    public static FileLog Sink { get; } = new(AppPaths.LogDir);

    public static void Info(string message) => Sink.Write("INFO", message);

    public static void Error(string message, Exception? e = null) =>
        Sink.Write("ERROR", e == null ? message : $"{message}: {e}");
}
