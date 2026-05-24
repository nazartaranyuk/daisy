namespace Daisy;

public interface ISettingsRepository
{
    string FilePath { get; }
    LauncherSettings Load();
    void Save(LauncherSettings settings);
}
