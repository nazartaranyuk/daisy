namespace Daisy;

public sealed class ServerMod
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class ServerCache
{
    public DateTime SavedAt { get; set; }
    public List<CachedServer> Servers { get; set; } = new();
}

public sealed class CachedServer
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int GamePort { get; set; }
    public int QueryPort { get; set; }
    public string Map { get; set; } = string.Empty;
    public int Players { get; set; }
    public int MaxPlayers { get; set; }
    public int PingMs { get; set; }
    public bool RequiresPassword { get; set; }
    public bool FirstPersonOnly { get; set; }
    public bool IsPvp { get; set; }
    public bool IsPve { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime LastSeen { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<ServerMod> Mods { get; set; } = new();
}
