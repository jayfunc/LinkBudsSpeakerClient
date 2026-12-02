using System.Windows;
using Wpf.Ui.Appearance;

namespace LinkBudsSpeaker;

public enum ThemeMode
{
    System,
    Light,
    Dark
}

public static class ThemeService
{
    public static ThemeMode Current { get; private set; } = ThemeMode.System;

    public static string Serialize(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        _ => "system"
    };

    public static ThemeMode Parse(string? value) => value?.ToLowerInvariant() switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => ThemeMode.System
    };

    public static void Apply(ThemeMode mode, bool persist = false)
    {
        Current = mode;
        var window = Application.Current?.MainWindow;
        if (mode == ThemeMode.System)
        {
            ApplicationThemeManager.Apply(ToAppTheme(ApplicationThemeManager.GetSystemTheme()));
            if (window is not null) SystemThemeWatcher.Watch(window);
        }
        else
        {
            if (window is not null) SystemThemeWatcher.UnWatch(window);
            ApplicationThemeManager.Apply(mode == ThemeMode.Light ? ApplicationTheme.Light : ApplicationTheme.Dark);
        }

        if (persist) SettingsStore.Update(s => s.Theme = Serialize(mode));
    }

    /// <summary>Starts following the OS theme when the saved mode is "system".</summary>
    public static void Attach(Window window)
    {
        if (Current == ThemeMode.System) SystemThemeWatcher.Watch(window);
    }

    private static ApplicationTheme ToAppTheme(SystemTheme theme) => theme switch
    {
        SystemTheme.Light => ApplicationTheme.Light,
        SystemTheme.HCWhite or SystemTheme.HCBlack or SystemTheme.HC1 or SystemTheme.HC2 => ApplicationTheme.HighContrast,
        _ => ApplicationTheme.Dark
    };
}
