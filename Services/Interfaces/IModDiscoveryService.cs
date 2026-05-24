namespace Daisy;

public interface IModDiscoveryService
{
    IEnumerable<ModItem> DiscoverMods(string gameRoot);
}
