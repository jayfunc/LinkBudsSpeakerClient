using System.Windows;
using LinkBudsSpeaker.ViewModels;
using Wpf.Ui.Controls;

namespace LinkBudsSpeaker;

public partial class MainWindow : FluentWindow
{
    private MainViewModel? _vm;

    public MainWindow()
    {
        InitializeComponent();
        NavView.SetPageProviderService(new AppPageProvider(() => _vm));
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _vm = new MainViewModel();
        DataContext = _vm;
        ThemeService.Attach(this);

        DeviceNavItem.IsActive = true;
        NavView.Navigate(typeof(Views.DevicePage), _vm);

        await _vm.InitializeAsync();
    }

    public void ShowSettingsPage()
    {
        DeviceNavItem.IsActive = false;
        SettingsNavItem.IsActive = true;
        NavView.Navigate(typeof(Views.SettingsPage), _vm);
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm?.Shutdown();
        base.OnClosed(e);
    }
}
