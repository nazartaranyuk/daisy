namespace Daisy;

public sealed class FileSystemModDiscoveryService : IModDiscoveryService
{
    private readonly IGameDetectionService _gameDetection;

    public FileSystemModDiscoveryService(IGameDetectionService gameDetection)
    {
        _gameDetection = gameDetection;
    }

    public IEnumerable<ModItem> DiscoverMods(string gameRoot)
    {
        foreach (var mod in GetAtMods(gameRoot, "Game folder")) yield return mod;
        foreach (var mod in GetAtMods(Path.Combine(gameRoot, "!Workshop"), "Steam Workshop link")) yield return mod;
        foreach (var mod in GetAtMods(Path.Combine(gameRoot, "!dzsal"), "DZSA link")) yield return mod;

        var workshopContent = _gameDetection.DetectWorkshopContentPath(gameRoot);
        if (workshopContent is null) yield break;

        foreach (var dir in SafeDirectories(workshopContent))
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "addons")))
                yield return new ModItem { Name = dir.Name, Source = "Workshop ID", Path = dir.FullName };
        }
    }

    private static IEnumerable<ModItem> GetAtMods(string root, string source)
    {
        if (!Directory.Exists(root)) yield break;
        foreach (var dir in SafeDirectories(root).Where(d => d.Name.StartsWith("@", StringComparison.Ordinal)))
            yield return new ModItem { Name = dir.Name, Source = source, Path = dir.FullName };
    }

    private static IEnumerable<DirectoryInfo> SafeDirectories(string path)
    {
        try { return new DirectoryInfo(path).EnumerateDirectories().ToList(); }
        catch { return Array.Empty<DirectoryInfo>(); }
    }
}
