using System.IO;
using System.Text.Json;

namespace LinkBudsSpeaker;

public sealed class AppSettings
{
    public string? LastMac { get; set; }
    public string? Language { get; set; }
    public string? Theme { get; set; }
}

public static class SettingsStore
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LinkBudsSpeaker", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings));
        }
        catch
        {
            // best effort only
        }
    }

    public static void Update(Action<AppSettings> change)
    {
        var settings = Load();
        change(settings);
        Save(settings);
    }
}
