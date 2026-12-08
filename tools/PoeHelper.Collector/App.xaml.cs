using System.Windows;

namespace PoeHelper.Collector;

// Usage: PoeHelper.Collector [--corpus <dir>]; the default corpus is the "corpus" folder next to PoeHelper.sln.
public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.ToString(), "PoE Helper Collector — ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var store = new CorpusStore(CorpusArgument(e.Args) ?? CorpusStore.DefaultRoot());
        var viewModel = new CollectorViewModel(store, new SampleRecorder(store), new GuideTracker(store));
        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
    }

    private static string? CorpusArgument(string[] args)
    {
        var index = Array.IndexOf(args, "--corpus");
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
