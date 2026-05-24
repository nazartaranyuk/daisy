namespace Daisy;

public interface IServerCacheRepository
{
    ServerCache? Load();
    void Save(IEnumerable<ServerItem> servers);
}
