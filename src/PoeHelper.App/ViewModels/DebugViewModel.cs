using System.Windows.Threading;
using PoeHelper.Infrastructure.Logging;

namespace PoeHelper.App.ViewModels;

public sealed partial class DebugViewModel : ObservableObject
{
    private const int MaxLines = 300;

    private readonly Queue<string> _lines = new();

    [ObservableProperty]
    private string _log = "";

    public DebugViewModel(FileLog fileLog, LiveStatus status)
    {
        Status = status;
        var dispatcher = Dispatcher.CurrentDispatcher;
        fileLog.Written += line => dispatcher.BeginInvoke(() => Append(line));
    }

    public LiveStatus Status { get; }

    [RelayCommand]
    private static void OpenLogs() => HomeViewModel.OpenFolder(AppPaths.LogDir);

    private void Append(string line)
    {
        _lines.Enqueue(line);
        while (_lines.Count > MaxLines)
            _lines.Dequeue();
        Log = string.Join(Environment.NewLine, _lines);
    }
}
