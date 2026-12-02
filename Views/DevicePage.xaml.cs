using System.Windows;
using System.Windows.Controls;
using LinkBudsSpeaker.ViewModels;

namespace LinkBudsSpeaker.Views;

public partial class DevicePage : Page
{
    public DevicePage()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OpenSettings_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.ShowSettingsPage();

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        await vm.ToggleConnectionAsync();
    }

    private async void RefreshAll_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        await vm.RefreshAllAsync();
    }

    private async void RefreshDevices_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        await vm.RefreshDevicesAsync();
    }

    private async void Dsee_Checked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (vm.DseeEnabled) return; // state push, not a user click
        await vm.SetDseeAsync(true);
    }

    private async void Dsee_Unchecked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (!vm.DseeEnabled) return;
        await vm.SetDseeAsync(false);
    }

    private async void ApplyEq_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        await vm.ApplyEqAsync();
    }

    private async void ResetEq_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        await vm.ResetEqAsync();
    }

    private async void BatteryCare_Checked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (vm.BatteryCare) return;
        await vm.SetBatteryCareAsync(true);
    }

    private async void BatteryCare_Unchecked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (!vm.BatteryCare) return;
        await vm.SetBatteryCareAsync(false);
    }

    private async void Led_Checked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (vm.LedOn) return;
        await vm.SetLedAsync(true);
    }

    private async void Led_Unchecked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (!vm.LedOn) return;
        await vm.SetLedAsync(false);
    }

    private async void RefreshEq_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        await vm.RefreshEqAsync();
    }

    private async void SwitchPlayback_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (sender is System.Windows.Controls.Button { Tag: PairedDeviceVm target }) await vm.SwitchPlaybackAsync(target);
    }

    private async void Source_Checked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (vm.SourceFree) return;
        await vm.SetSourceFreeAsync(true);
    }

    private async void Source_Unchecked(object sender, RoutedEventArgs e)
    {
        if (Vm is not { IsConnected: true } vm) return;
        if (!vm.SourceFree) return;
        await vm.SetSourceFreeAsync(false);
    }

    private void ToggleAddress_Click(object sender, RoutedEventArgs e) => Vm?.ToggleAddressVisibility();
}
