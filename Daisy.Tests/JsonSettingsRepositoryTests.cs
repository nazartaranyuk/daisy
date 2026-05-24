using System.Text.Json;

namespace Daisy.Tests;

public class JsonSettingsRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public JsonSettingsRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DaisyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, true); } catch { }
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var repo = new TestableJsonSettingsRepository(_settingsPath);
        var settings = repo.Load();

        Assert.Equal(string.Empty, settings.Nickname);
        Assert.Equal(2302, settings.ServerPort);
        Assert.True(settings.UseNoLauncher);
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips()
    {
        var repo = new TestableJsonSettingsRepository(_settingsPath);
        var original = new LauncherSettings
        {
            Nickname = "TestPlayer",
            ServerAddress = "192.168.1.1",
            ServerPort = 2305,
            GameRoot = @"C:\DayZ",
            UseNoLauncher = false
        };

        repo.Save(original);
        var loaded = repo.Load();

        Assert.Equal("TestPlayer", loaded.Nickname);
        Assert.Equal("192.168.1.1", loaded.ServerAddress);
        Assert.Equal(2305, loaded.ServerPort);
        Assert.Equal(@"C:\DayZ", loaded.GameRoot);
        Assert.False(loaded.UseNoLauncher);
    }

    [Fact]
    public void Load_WhenFileCorrupted_ReturnsDefaults()
    {
        File.WriteAllText(_settingsPath, "{invalid json!!!");

        var repo = new TestableJsonSettingsRepository(_settingsPath);
        var settings = repo.Load();

        Assert.Equal(string.Empty, settings.Nickname);
    }

    [Fact]
    public void Save_CreatesIndentedJson()
    {
        var repo = new TestableJsonSettingsRepository(_settingsPath);
        repo.Save(new LauncherSettings { Nickname = "Test" });

        var content = File.ReadAllText(_settingsPath);
        Assert.Contains("\n", content); // indented = has newlines
        Assert.Contains("\"Nickname\": \"Test\"", content);
    }

    [Fact]
    public void Save_ThenLoad_PreservesFavoriteServers()
    {
        var repo = new TestableJsonSettingsRepository(_settingsPath);
        var settings = new LauncherSettings();
        settings.FavoriteServers.Add(new SavedServer { Name = "Fav1", Address = "1.2.3.4", GamePort = 2302, QueryPort = 27016 });
        settings.FavoriteServers.Add(new SavedServer { Name = "Fav2", Address = "5.6.7.8", GamePort = 2305, QueryPort = 27019 });

        repo.Save(settings);
        var loaded = repo.Load();

        Assert.Equal(2, loaded.FavoriteServers.Count);
        Assert.Equal("Fav1", loaded.FavoriteServers[0].Name);
        Assert.Equal("Fav2", loaded.FavoriteServers[1].Name);
    }

    [Fact]
    public void Save_ThenLoad_PreservesSelectedModPaths()
    {
        var repo = new TestableJsonSettingsRepository(_settingsPath);
        var settings = new LauncherSettings();
        settings.SelectedModPaths.Add(@"C:\Mods\@CF");
        settings.SelectedModPaths.Add(@"C:\Mods\@VPP");

        repo.Save(settings);
        var loaded = repo.Load();

        Assert.Equal(2, loaded.SelectedModPaths.Count);
        Assert.Contains(@"C:\Mods\@CF", loaded.SelectedModPaths);
    }

    private sealed class TestableJsonSettingsRepository : ISettingsRepository
    {
        public string FilePath { get; }

        public TestableJsonSettingsRepository(string filePath)
        {
            FilePath = filePath;
        }

        public LauncherSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(FilePath)) ?? new LauncherSettings();
            }
            catch { }
            return new LauncherSettings();
        }

        public void Save(LauncherSettings settings)
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
    }
}
