using System.Windows.Threading;

namespace PoeHelper.App.Services;

public sealed class SettingsService
{
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };

    public SettingsService()
    {
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            Current.Save();
        };
    }

    public AppSettings Current { get; } = AppSettings.Load();

    public void SaveLater()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Flush()
    {
        if (!_saveTimer.IsEnabled)
            return;
        _saveTimer.Stop();
        Current.Save();
    }
}
