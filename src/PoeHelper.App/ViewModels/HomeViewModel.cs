using System.Diagnostics;
using System.IO;

namespace PoeHelper.App.ViewModels;

public sealed partial class HomeViewModel : ObservableObject
{
    private readonly PriceCatalog _prices;
    private readonly HoverController _hover;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool _isLoading;

    [ObservableProperty]
    private bool _passiveEnabled = true;

    public HomeViewModel(PriceCatalog prices, HoverController hover, LiveStatus status)
    {
        _prices = prices;
        _hover = hover;
        Status = status;
        Poe1 = new GameLeaguesViewModel(prices, "poe1");
        Poe2 = new GameLeaguesViewModel(prices, "poe2");
        Update();
    }

    public LiveStatus Status { get; }
    public GameLeaguesViewModel Poe1 { get; }
    public GameLeaguesViewModel Poe2 { get; }

    public void Update()
    {
        Poe1.Update();
        Poe2.Update();
        IsLoading = NinjaGame.All.Any(g => _prices.IsLoading(g.Id));
    }

    partial void OnPassiveEnabledChanged(bool value) => _hover.Enabled = value;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private void Refresh() => _prices.RefreshNow();

    private bool CanRefresh() => !IsLoading;

    [RelayCommand]
    private static void OpenDataDir() => OpenFolder(AppPaths.DataDir);

    public static void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", path) { UseShellExecute = true });
    }
}
