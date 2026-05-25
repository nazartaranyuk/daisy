namespace Daisy;

public sealed record LaunchOptions(
    string GameRoot,
    string? SteamExe,
    string? ServerAddress,
    int ServerPort,
    string? Password,
    bool UseNoLauncher,
    bool UseBattleEye,
    string Nickname,
    string ExtraArgs,
    IReadOnlyList<string> SelectedModPaths
);
