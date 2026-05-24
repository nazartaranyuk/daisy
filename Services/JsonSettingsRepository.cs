using System.Text.Json;

namespace Daisy;

public sealed class JsonSettingsRepository : ISettingsRepository
{
    public string FilePath { get; } = BuildFilePath();

    public LauncherSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(FilePath)) ?? new LauncherSettings();
        }
        catch { }

        return new LauncherSettings();
    }

    public void Save(LauncherSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }

    private static string BuildFilePath()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Daisy");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "settings.json");
    }
}
