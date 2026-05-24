namespace Daisy.Tests;

public class LauncherSettingsTests
{
    [Fact]
    public void DefaultValues_AreCorrect()
    {
        var settings = new LauncherSettings();
        Assert.Equal(string.Empty, settings.Nickname);
        Assert.Equal(string.Empty, settings.ExtraArgs);
        Assert.True(settings.UseNoLauncher);
        Assert.Equal(string.Empty, settings.ServerAddress);
        Assert.Equal(2302, settings.ServerPort);
        Assert.Equal(27016, settings.QueryPort);
        Assert.Equal(string.Empty, settings.GameRoot);
        Assert.Equal(string.Empty, settings.SteamExe);
        Assert.Empty(settings.SelectedModPaths);
        Assert.Empty(settings.FavoriteServers);
        Assert.Null(settings.LastServer);
        Assert.Null(settings.LastConnectedAt);
    }

    [Fact]
    public void SelectedModPaths_CanAddAndRetrieve()
    {
        var settings = new LauncherSettings();
        settings.SelectedModPaths.Add(@"C:\Mods\@CF");
        settings.SelectedModPaths.Add(@"C:\Mods\@Community-Online-Tools");

        Assert.Equal(2, settings.SelectedModPaths.Count);
        Assert.Contains(@"C:\Mods\@CF", settings.SelectedModPaths);
    }

    [Fact]
    public void FavoriteServers_CanAddAndRetrieve()
    {
        var settings = new LauncherSettings();
        settings.FavoriteServers.Add(new SavedServer
        {
            Name = "My Server",
            Address = "192.168.1.1",
            GamePort = 2302,
            QueryPort = 27016
        });

        Assert.Single(settings.FavoriteServers);
        Assert.Equal("My Server", settings.FavoriteServers[0].Name);
    }
}

public class SavedServerTests
{
    [Fact]
    public void DefaultValues_AreCorrect()
    {
        var saved = new SavedServer();
        Assert.Equal(string.Empty, saved.Name);
        Assert.Equal(string.Empty, saved.Address);
        Assert.Equal(2302, saved.GamePort);
        Assert.Equal(27016, saved.QueryPort);
    }
}

public class LaunchOptionsTests
{
    [Fact]
    public void Record_Equality_Works()
    {
        var a = new LaunchOptions(
            GameRoot: @"C:\DayZ",
            SteamExe: @"C:\Steam\steam.exe",
            ServerAddress: "192.168.1.1",
            ServerPort: 2302,
            Password: "secret",
            UseNoLauncher: true,
            Nickname: "Player1",
            ExtraArgs: "-nosplash",
            SelectedModPaths: new List<string> { "@CF" });

        var b = a with { };

        Assert.Equal(a, b);
    }

    [Fact]
    public void Record_Inequality_Works()
    {
        var a = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: true,
            Nickname: "P1", ExtraArgs: "", SelectedModPaths: Array.Empty<string>());

        var b = a with { Nickname = "P2" };

        Assert.NotEqual(a, b);
    }
}

public class ServerModelsTests
{
    [Fact]
    public void ServerCache_DefaultValues()
    {
        var cache = new ServerCache();
        Assert.Equal(default, cache.SavedAt);
        Assert.Empty(cache.Servers);
    }

    [Fact]
    public void CachedServer_DefaultValues()
    {
        var cached = new CachedServer();
        Assert.Equal(string.Empty, cached.Name);
        Assert.Equal(string.Empty, cached.Address);
        Assert.Equal(0, cached.GamePort);
        Assert.Equal(0, cached.QueryPort);
    }

    [Fact]
    public void ServerMod_DefaultValues()
    {
        var mod = new ServerMod();
        Assert.Equal(string.Empty, mod.Id);
        Assert.Equal(string.Empty, mod.Name);
    }
}
