using System.Text.Json;

namespace Daisy;

public sealed class JsonServerCacheRepository : IServerCacheRepository
{
    private const int CacheLimit = 12000;

    public ServerCache? Load()
    {
        try
        {
            if (!File.Exists(CacheFilePath)) return null;
            return JsonSerializer.Deserialize<ServerCache>(File.ReadAllText(CacheFilePath));
        }
        catch
        {
            return null;
        }
    }

    public void Save(IEnumerable<ServerItem> servers)
    {
        try
        {
            var cache = new ServerCache
            {
                SavedAt = DateTime.Now,
                Servers = servers
                    .Where(s => !string.IsNullOrWhiteSpace(s.Address))
                    .OrderByDescending(s => s.IsFavorite)
                    .ThenBy(s => s.PingMs <= 0 ? int.MaxValue : s.PingMs)
                    .Take(CacheLimit)
                    .Select(s => new CachedServer
                    {
                        Name = s.Name,
                        Address = s.Address,
                        GamePort = s.GamePort,
                        QueryPort = s.QueryPort,
                        Map = s.Map,
                        Players = s.Players,
                        MaxPlayers = s.MaxPlayers,
                        PingMs = s.PingMs,
                        RequiresPassword = s.RequiresPassword,
                        FirstPersonOnly = s.FirstPersonOnly,
                        IsPvp = s.IsPvp,
                        IsPve = s.IsPve,
                        Version = s.Version,
                        LastSeen = s.LastSeen,
                        Status = s.Status,
                        Mods = s.Mods
                    })
                    .ToList()
            };
            var json = JsonSerializer.Serialize(cache, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(CacheFilePath, json);
        }
        catch { }
    }

    private static string CacheFilePath
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Daisy");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "servers-cache.json");
        }
    }
}
