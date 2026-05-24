namespace Daisy.Tests;

public class FileSystemModDiscoveryServiceTests : IDisposable
{
    private readonly string _tempRoot;

    public FileSystemModDiscoveryServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "DaisyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, true); } catch { }
    }

    [Fact]
    public void DiscoverMods_WhenGameRootNotExist_ReturnsEmpty()
    {
        var detection = new FakeGameDetectionService();
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(@"C:\NonExistentPath").ToList();

        Assert.Empty(mods);
    }

    [Fact]
    public void DiscoverMods_FindsAtModsInGameRoot()
    {
        Directory.CreateDirectory(Path.Combine(_tempRoot, "@CommunityFramework"));
        Directory.CreateDirectory(Path.Combine(_tempRoot, "@VPPAdminTools"));
        Directory.CreateDirectory(Path.Combine(_tempRoot, "normalDir"));

        var detection = new FakeGameDetectionService();
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        Assert.Equal(2, mods.Count);
        Assert.All(mods, m => Assert.StartsWith("@", m.Name));
        Assert.All(mods, m => Assert.Equal("Game folder", m.Source));
    }

    [Fact]
    public void DiscoverMods_FindsWorkshopLinkMods()
    {
        var workshopLink = Path.Combine(_tempRoot, "!Workshop");
        Directory.CreateDirectory(workshopLink);
        Directory.CreateDirectory(Path.Combine(workshopLink, "@Expansion"));
        Directory.CreateDirectory(Path.Combine(workshopLink, "@BuilderItems"));

        var detection = new FakeGameDetectionService();
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        var workshopMods = mods.Where(m => m.Source == "Steam Workshop link").ToList();
        Assert.Equal(2, workshopMods.Count);
    }

    [Fact]
    public void DiscoverMods_FindsDzsaLinkMods()
    {
        var dzsalLink = Path.Combine(_tempRoot, "!dzsal");
        Directory.CreateDirectory(dzsalLink);
        Directory.CreateDirectory(Path.Combine(dzsalLink, "@SomeMod"));

        var detection = new FakeGameDetectionService();
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        var dzsaMods = mods.Where(m => m.Source == "DZSA link").ToList();
        Assert.Single(dzsaMods);
    }

    [Fact]
    public void DiscoverMods_FindsWorkshopContentMods()
    {
        var workshopContent = Path.Combine(_tempRoot, "workshop", "content", "221100");
        var modDir = Path.Combine(workshopContent, "1559212036");
        var addonsDir = Path.Combine(modDir, "addons");
        Directory.CreateDirectory(addonsDir);

        var detection = new FakeGameDetectionService(workshopContentPath: workshopContent);
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        var workshopIdMods = mods.Where(m => m.Source == "Workshop ID").ToList();
        Assert.Single(workshopIdMods);
        Assert.Equal("1559212036", workshopIdMods[0].Name);
    }

    [Fact]
    public void DiscoverMods_WorkshopContentWithoutAddons_IsSkipped()
    {
        var workshopContent = Path.Combine(_tempRoot, "workshop", "content", "221100");
        var modDir = Path.Combine(workshopContent, "1559212036");
        Directory.CreateDirectory(modDir); // no addons subdir

        var detection = new FakeGameDetectionService(workshopContentPath: workshopContent);
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        var workshopIdMods = mods.Where(m => m.Source == "Workshop ID").ToList();
        Assert.Empty(workshopIdMods);
    }

    [Fact]
    public void DiscoverMods_SetsCorrectPaths()
    {
        Directory.CreateDirectory(Path.Combine(_tempRoot, "@TestMod"));

        var detection = new FakeGameDetectionService();
        var service = new FileSystemModDiscoveryService(detection);

        var mods = service.DiscoverMods(_tempRoot).ToList();

        Assert.Single(mods);
        Assert.Equal(Path.Combine(_tempRoot, "@TestMod"), mods[0].Path);
        Assert.Equal("@TestMod", mods[0].Name);
    }

    private sealed class FakeGameDetectionService : IGameDetectionService
    {
        private readonly string? _workshopContentPath;

        public FakeGameDetectionService(string? workshopContentPath = null)
        {
            _workshopContentPath = workshopContentPath;
        }

        public string? DetectGameRoot() => null;
        public string? DetectSteamExe() => null;
        public string? DetectWorkshopContentPath(string gameRoot) => _workshopContentPath;
    }
}
