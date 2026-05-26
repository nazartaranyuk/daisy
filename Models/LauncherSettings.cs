namespace Daisy;

public sealed class LauncherSettings
{
    public string Language { get; set; } = "en";
    public string Palette { get; set; } = "amber";
    public string Nickname { get; set; } = string.Empty;
    public string ExtraArgs { get; set; } = string.Empty;
    public bool UseNoLauncher { get; set; } = true;
    public bool UseBattleEye { get; set; } = true;
    public string ServerAddress { get; set; } = string.Empty;
    public int ServerPort { get; set; } = 2302;
    public int QueryPort { get; set; } = 27016;
    public string GameRoot { get; set; } = string.Empty;
    public string SteamExe { get; set; } = string.Empty;
    public List<string> SelectedModPaths { get; set; } = new();
    public List<SavedServer> FavoriteServers { get; set; } = new();
    public SavedServer? LastServer { get; set; }
    public DateTime? LastConnectedAt { get; set; }
    public string LastServerMap { get; set; } = string.Empty;
    public string LastServerVersion { get; set; } = string.Empty;
    public int LastServerPlayers { get; set; }
    public int LastServerMaxPlayers { get; set; }
    public bool LastServerFirstPersonOnly { get; set; }
}

public sealed class SavedServer
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int GamePort { get; set; } = 2302;
    public int QueryPort { get; set; } = 27016;
}
