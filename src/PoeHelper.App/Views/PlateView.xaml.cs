using System.Windows;
using System.Windows.Media;
using PoeHelper.App.ViewModels;

namespace PoeHelper.App.Views;

public partial class PlateView
{
    public PlateView()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateDpi();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        UpdateDpi();
    }

    private void UpdateDpi()
    {
        if (DataContext is PlateViewModel vm)
            vm.SetDpi(VisualTreeHelper.GetDpi(this).DpiScaleX);
    }
}
