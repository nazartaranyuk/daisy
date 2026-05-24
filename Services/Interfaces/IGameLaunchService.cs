namespace Daisy;

public interface IGameLaunchService
{
    string Launch(LaunchOptions options);
    string BuildLaunchPreview(LaunchOptions options);
    void OpenOfficialLauncher(string gameRoot);
    void OpenWorkshop();
    void OpenGameFolder(string gameRoot);
}
