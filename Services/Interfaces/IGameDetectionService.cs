namespace Daisy;

public interface IGameDetectionService
{
    string? DetectGameRoot();
    string? DetectSteamExe();
    string? DetectWorkshopContentPath(string gameRoot);
}
