using System.Net;

namespace Daisy;

public interface IServerQueryService
{
    Task<ServerItem> QueryA2sAsync(string address, int gamePort, int queryPort);
    Task<List<ServerItem>> QueryDzsaPublicServersAsync();
    Task<List<IPEndPoint>> QuerySteamMasterAsync(int limit);
}
