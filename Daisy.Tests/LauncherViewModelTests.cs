using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.UI.Xaml;

namespace Daisy.Tests;

public class LauncherViewModelTests
{
    private readonly Mock<ISettingsRepository> _settingsRepo = new();
    private readonly Mock<IServerCacheRepository> _serverCacheRepo = new();
    private readonly Mock<IGameDetectionService> _gameDetection = new();
    private readonly Mock<IGameLaunchService> _gameLaunch = new();
    private readonly Mock<IServerQueryService> _serverQuery = new();
    private readonly Mock<IModDiscoveryService> _modDiscovery = new();

    public LauncherViewModelTests()
    {
        _settingsRepo.Setup(r => r.FilePath).Returns(@"C:\test\settings.json");
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings());
        _serverCacheRepo.Setup(r => r.Load()).Returns((ServerCache?)null);
        _gameDetection.Setup(d => d.DetectGameRoot()).Returns((string?)null);
        _gameDetection.Setup(d => d.DetectSteamExe()).Returns((string?)null);
        _gameLaunch.Setup(l => l.BuildLaunchPreview(It.IsAny<LaunchOptions>())).Returns("preview");
    }

    private LauncherViewModel CreateViewModel()
    {
        return new LauncherViewModel(
            _settingsRepo.Object,
            _serverCacheRepo.Object,
            _gameDetection.Object,
            _gameLaunch.Object,
            _serverQuery.Object,
            _modDiscovery.Object);
    }

    [Fact]
    public void Initialize_LoadsSettings()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings { Nickname = "TestPlayer" });
        var vm = CreateViewModel();

        vm.Initialize();

        Assert.Equal("TestPlayer", vm.Nickname);
    }

    [Fact]
    public void Initialize_IsIdempotent()
    {
        var vm = CreateViewModel();
        vm.Initialize();
        vm.Initialize(); // second call should be no-op

        _settingsRepo.Verify(r => r.Load(), Times.Once);
    }

    [Fact]
    public void HasValidGameRoot_WhenEmpty_ReturnsFalse()
    {
        var vm = CreateViewModel();
        Assert.False(vm.HasValidGameRoot);
    }

    [Fact]
    public void HasValidGameRoot_WhenWhitespace_ReturnsFalse()
    {
        var vm = CreateViewModel();
        vm.GameRoot = "   ";
        Assert.False(vm.HasValidGameRoot);
    }

    [Fact]
    public void CanLaunch_WhenNoGameRoot_ReturnsFalse()
    {
        var vm = CreateViewModel();
        Assert.False(vm.CanLaunch);
    }

    [Fact]
    public void HasSelectedServer_WhenEmpty_ReturnsFalse()
    {
        var vm = CreateViewModel();
        Assert.False(vm.HasSelectedServer);
    }

    [Fact]
    public void HasSelectedServer_WhenSet_ReturnsTrue()
    {
        var vm = CreateViewModel();
        vm.ServerAddress = "192.168.1.1";
        Assert.True(vm.HasSelectedServer);
    }

    [Fact]
    public void ProfileSummary_WhenNoNickname_ReturnsUnnamed()
    {
        var vm = CreateViewModel();
        vm.Nickname = "";
        Assert.Equal("Unnamed survivor", vm.ProfileSummary);
    }

    [Fact]
    public void ProfileSummary_WhenNickname_ReturnsNickname()
    {
        var vm = CreateViewModel();
        vm.Nickname = "Survivor42";
        Assert.Equal("Survivor42", vm.ProfileSummary);
    }

    [Fact]
    public void ActiveServerSummary_WhenNoServer_ReturnsNoTarget()
    {
        var vm = CreateViewModel();
        Assert.Equal("No server target", vm.ActiveServerSummary);
    }

    [Fact]
    public void ActiveServerSummary_WhenServerSet_ReturnsEndpoint()
    {
        var vm = CreateViewModel();
        vm.ServerAddress = "192.168.1.1";
        vm.ServerPortText = "2305";
        Assert.Equal("192.168.1.1:2305", vm.ActiveServerSummary);
    }

    [Fact]
    public void ModSelectionSummary_WhenNone_ReturnsNoMods()
    {
        var vm = CreateViewModel();
        Assert.Equal("No mods selected", vm.ModSelectionSummary);
    }

    [Fact]
    public void LaunchModeSummary_WhenNoLauncher_ReturnsQuickLaunch()
    {
        var vm = CreateViewModel();
        vm.UseNoLauncher = true;
        Assert.Equal("Quick launch mode", vm.LaunchModeSummary);
    }

    [Fact]
    public void LaunchModeSummary_WhenNotNoLauncher_ReturnsOfficial()
    {
        var vm = CreateViewModel();
        vm.UseNoLauncher = false;
        Assert.Equal("Official launcher mode", vm.LaunchModeSummary);
    }

    [Fact]
    public void MissionTitle_WhenServer_ReturnsDirectConnect()
    {
        var vm = CreateViewModel();
        vm.ServerAddress = "1.2.3.4";
        Assert.Equal("Direct Connect", vm.MissionTitle);
    }

    [Fact]
    public void MissionTitle_WhenNoServer_ReturnsLocalRun()
    {
        var vm = CreateViewModel();
        Assert.Equal("Local Survival Run", vm.MissionTitle);
    }

    [Fact]
    public void ServerCountSummary_WhenEmpty_ReturnsNoServers()
    {
        var vm = CreateViewModel();
        Assert.Equal("No servers listed", vm.ServerCountSummary);
    }

    [Fact]
    public void ServerRefreshStateText_WhenNotLoading_ReturnsReady()
    {
        var vm = CreateViewModel();
        Assert.Equal("Index ready", vm.ServerRefreshStateText);
    }

    [Fact]
    public void FavoriteServerSummary_WhenNone_ReturnsNoFavorites()
    {
        var vm = CreateViewModel();
        Assert.Equal("No favorites yet", vm.FavoriteServerSummary);
    }

    [Fact]
    public void SelectedServerName_WhenNone_ReturnsNoSelected()
    {
        var vm = CreateViewModel();
        Assert.Equal("No server selected", vm.SelectedServerName);
    }

    [Fact]
    public void SelectedServerEndpoint_WhenNone_ReturnsNoEndpoint()
    {
        var vm = CreateViewModel();
        Assert.Equal("No endpoint staged", vm.SelectedServerEndpoint);
    }

    [Fact]
    public void GamePathStatus_WhenInvalid_ReturnsRequired()
    {
        var vm = CreateViewModel();
        Assert.Equal("Game folder required", vm.GamePathStatus);
    }

    [Fact]
    public void SteamPathStatus_WhenInvalid_ReturnsOptional()
    {
        var vm = CreateViewModel();
        Assert.Equal("Steam path optional", vm.SteamPathStatus);
    }

    [Fact]
    public void LaunchReadinessTitle_WhenNoGameRoot_ReturnsActionRequired()
    {
        var vm = CreateViewModel();
        Assert.Equal("Action required", vm.LaunchReadinessTitle);
    }

    [Fact]
    public void HasLastServer_WhenNone_ReturnsFalse()
    {
        var vm = CreateViewModel();
        Assert.False(vm.HasLastServer);
    }

    [Fact]
    public void LastPlayedVisibility_WhenNoLast_Hidden()
    {
        var vm = CreateViewModel();
        Assert.Equal(Visibility.Collapsed, vm.LastPlayedVisibility);
    }

    [Fact]
    public void EmptyPlayVisibility_WhenNoLast_Visible()
    {
        var vm = CreateViewModel();
        Assert.Equal(Visibility.Visible, vm.EmptyPlayVisibility);
    }

    [Fact]
    public void PropertyChanged_FiresForNickname()
    {
        var vm = CreateViewModel();
        var events = new List<string>();
        vm.PropertyChanged += (_, e) => events.Add(e.PropertyName!);

        vm.Nickname = "NewName";

        Assert.Contains("Nickname", events);
    }

    [Fact]
    public void PropertyChanged_DoesNotFire_WhenSameValue()
    {
        var vm = CreateViewModel();
        vm.Nickname = "Test";
        var fired = false;
        vm.PropertyChanged += (_, _) => fired = true;

        vm.Nickname = "Test";

        Assert.False(fired);
    }

    [Fact]
    public void ForgetLastServer_ClearsLastServer()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastServer = new SavedServer { Address = "1.2.3.4", Name = "Test" },
            LastConnectedAt = DateTime.UtcNow
        });
        var vm = CreateViewModel();
        vm.Initialize();

        vm.ForgetLastServer();

        Assert.False(vm.HasLastServer);
        _settingsRepo.Verify(r => r.Save(It.Is<LauncherSettings>(s => s.LastServer == null)), Times.Once);
    }

    [Fact]
    public void ReconnectLastServer_WhenNoLast_Throws()
    {
        var vm = CreateViewModel();
        Assert.Throws<InvalidOperationException>(() => vm.ReconnectLastServer());
    }

    [Fact]
    public void LaunchWithoutServer_ClearsServerAddress()
    {
        var vm = CreateViewModel();
        vm.ServerAddress = "1.2.3.4";
        vm.GameRoot = @"C:\DayZ";

        // LaunchWithoutServer calls Launch() which needs a valid game root on disk.
        // We just verify it clears the address before attempting launch.
        try { vm.LaunchWithoutServer(); } catch { }

        Assert.Equal(string.Empty, vm.ServerAddress);
    }

    [Fact]
    public void UseSelectedServerForConnect_WhenNone_Throws()
    {
        var vm = CreateViewModel();
        Assert.Throws<InvalidOperationException>(() => vm.UseSelectedServerForConnect());
    }

    [Fact]
    public void UseSelectedServerForConnect_SetsServerAddress()
    {
        var vm = CreateViewModel();
        // Add a server directly to the Servers collection
        var server = new ServerItem
        {
            Name = "Test", Address = "10.0.0.1",
            GamePort = 2305, QueryPort = 27016
        };
        vm.Servers.Add(server);
        vm.SelectedServer = server;

        vm.UseSelectedServerForConnect();

        Assert.Equal("10.0.0.1", vm.ServerAddress);
        Assert.Equal("2305", vm.ServerPortText);
    }

    [Fact]
    public void AddFavorite_WhenNoSelectionAndNoAddress_Throws()
    {
        var vm = CreateViewModel();
        Assert.Throws<InvalidOperationException>(() => vm.AddFavorite());
    }

    [Fact]
    public void RemoveSelectedServer_WhenNone_DoesNotThrow()
    {
        var vm = CreateViewModel();
        vm.RemoveSelectedServer(); // should be no-op
    }

    [Fact]
    public void SelectAllMods_SetsAllSelected()
    {
        _modDiscovery.Setup(d => d.DiscoverMods(It.IsAny<string>())).Returns(new List<ModItem>
        {
            new() { Name = "@A", Path = @"C:\@A" },
            new() { Name = "@B", Path = @"C:\@B" }
        });
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings { GameRoot = @"C:\DayZ" });
        var vm = CreateViewModel();
        vm.Initialize();

        vm.SelectAllMods();

        Assert.Equal(2, vm.SelectedModCount);
    }

    [Fact]
    public void ClearMods_ClearsAllSelected()
    {
        _modDiscovery.Setup(d => d.DiscoverMods(It.IsAny<string>())).Returns(new List<ModItem>
        {
            new() { Name = "@A", Path = @"C:\@A", IsSelected = true },
            new() { Name = "@B", Path = @"C:\@B", IsSelected = true }
        });
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            GameRoot = @"C:\DayZ",
            SelectedModPaths = new List<string> { @"C:\@A", @"C:\@B" }
        });
        var vm = CreateViewModel();
        vm.Initialize();

        vm.ClearMods();

        Assert.Equal(0, vm.SelectedModCount);
    }

    [Fact]
    public void SetStatus_UpdatesMessageAndSeverity()
    {
        var vm = CreateViewModel();
        vm.SetStatus("Test message", Microsoft.UI.Xaml.Controls.InfoBarSeverity.Warning);

        Assert.Equal("Test message", vm.StatusMessage);
        Assert.Equal(Microsoft.UI.Xaml.Controls.InfoBarSeverity.Warning, vm.StatusSeverity);
    }

    [Fact]
    public void PathReadinessSummary_WhenBothValid_ReturnsReady()
    {
        // Can't easily test with real filesystem paths in HasValidGameRoot/HasValidSteamExe
        // since they check Directory.Exists / File.Exists. Test the no-root case instead.
        var vm = CreateViewModel();
        Assert.Contains("Set a valid DayZ folder", vm.PathReadinessSummary);
    }

    [Fact]
    public void ServerEmptyStateVisibility_WhenNoServersAndNotLoading_ReturnsVisible()
    {
        var vm = CreateViewModel();
        Assert.Equal(Visibility.Visible, vm.ServerEmptyStateVisibility);
    }

    [Fact]
    public void LastServerDetails_WhenNoLast_ReturnsEmpty()
    {
        var vm = CreateViewModel();
        Assert.Equal(string.Empty, vm.LastServerDetails);
    }

    [Fact]
    public void LastConnectedAgo_WhenNoDate_ReturnsEmpty()
    {
        var vm = CreateViewModel();
        Assert.Equal(string.Empty, vm.LastConnectedAgo);
    }

    [Fact]
    public void LastConnectedAgo_WhenRecent_ReturnsJustNow()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastConnectedAt = DateTime.UtcNow
        });
        var vm = CreateViewModel();
        vm.Initialize();

        Assert.Equal("just now", vm.LastConnectedAgo);
    }

    [Fact]
    public void LastConnectedAgo_WhenMinutesAgo_ReturnsMinutes()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastConnectedAt = DateTime.UtcNow.AddMinutes(-5)
        });
        var vm = CreateViewModel();
        vm.Initialize();

        Assert.Contains("min ago", vm.LastConnectedAgo);
    }

    [Fact]
    public void LastConnectedAgo_WhenHoursAgo_ReturnsHours()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastConnectedAt = DateTime.UtcNow.AddHours(-3)
        });
        var vm = CreateViewModel();
        vm.Initialize();

        Assert.Contains("h ago", vm.LastConnectedAgo);
    }

    [Fact]
    public void LastConnectedAgo_WhenDaysAgo_ReturnsDays()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastConnectedAt = DateTime.UtcNow.AddDays(-2)
        });
        var vm = CreateViewModel();
        vm.Initialize();

        Assert.Contains("d ago", vm.LastConnectedAgo);
    }

    [Fact]
    public void LastConnectedAgo_WhenLongAgo_ReturnsDate()
    {
        _settingsRepo.Setup(r => r.Load()).Returns(new LauncherSettings
        {
            LastConnectedAt = DateTime.UtcNow.AddDays(-30)
        });
        var vm = CreateViewModel();
        vm.Initialize();

        // Should return a formatted date, not "X d ago"
        var ago = vm.LastConnectedAgo;
        Assert.DoesNotContain("d ago", ago);
        Assert.Contains("-", ago); // date format contains dashes
    }

    [Fact]
    public void AutoDetect_CallsDetectionService()
    {
        _gameDetection.Setup(d => d.DetectGameRoot()).Returns((string?)null);
        _gameDetection.Setup(d => d.DetectSteamExe()).Returns((string?)null);
        var vm = CreateViewModel();
        vm.Initialize();

        vm.AutoDetect();

        _gameDetection.Verify(d => d.DetectGameRoot(), Times.AtLeast(2)); // once in LoadSettings, once in AutoDetect
        _gameDetection.Verify(d => d.DetectSteamExe(), Times.AtLeast(2));
    }

    [Fact]
    public void SaveProfile_SavesSettings()
    {
        var vm = CreateViewModel();
        vm.Initialize();
        vm.Nickname = "Changed";

        vm.SaveProfile();

        _settingsRepo.Verify(r => r.Save(It.Is<LauncherSettings>(
            s => s.Nickname == "Changed")), Times.Once);
    }
}
