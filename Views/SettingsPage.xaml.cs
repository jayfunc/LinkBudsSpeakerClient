using System.Windows;
using System.Windows.Controls;
using LinkBudsSpeaker.Localization;

namespace LinkBudsSpeaker.Views;

public partial class SettingsPage : Page
{
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loc.LanguageChanged += Populate;
        Populate();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Loc.LanguageChanged -= Populate;

    private void Populate()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(Populate);
            return;
        }

        _loading = true;
        try
        {
            LanguageCombo.Items.Clear();
            LanguageCombo.Items.Add("简体中文");
            LanguageCombo.Items.Add("English");
            LanguageCombo.SelectedIndex = Loc.IsChinese ? 0 : 1;

            ThemeCombo.Items.Clear();
            ThemeCombo.Items.Add(Loc.Get("Settings.ThemeSystem"));
            ThemeCombo.Items.Add(Loc.Get("Settings.ThemeLight"));
            ThemeCombo.Items.Add(Loc.Get("Settings.ThemeDark"));
            ThemeCombo.SelectedIndex = ThemeService.Current switch
            {
                ThemeMode.Light => 1,
                ThemeMode.Dark => 2,
                _ => 0
            };
        }
        finally
        {
            _loading = false;
        }
    }

    private void Language_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var language = LanguageCombo.SelectedIndex == 1 ? Loc.English : Loc.Chinese;
        if (Loc.IsChinese == (language == Loc.Chinese)) return;
        Loc.Apply(language);
        SettingsStore.Update(s => s.Language = language);
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var mode = ThemeCombo.SelectedIndex switch
        {
            1 => ThemeMode.Light,
            2 => ThemeMode.Dark,
            _ => ThemeMode.System
        };
        if (mode == ThemeService.Current) return;
        ThemeService.Apply(mode, persist: true);
    }
}
