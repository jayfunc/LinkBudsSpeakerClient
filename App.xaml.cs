using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using LinkBudsSpeaker.Localization;

namespace LinkBudsSpeaker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var settings = SettingsStore.Load();
        Loc.Apply(settings.Language ?? DefaultLanguage());
        ThemeService.Apply(ThemeService.Parse(settings.Theme));
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private static string DefaultLanguage() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? Loc.Chinese
            : Loc.English;

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LinkBudsSpeaker");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "crash.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // logging is best effort
        }

        MessageBox.Show(Loc.Format("Crash.Message", e.Exception.Message),
            "LinkBuds Speaker", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
