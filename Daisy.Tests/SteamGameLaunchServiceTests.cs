namespace Daisy.Tests;

public class SteamGameLaunchServiceTests
{
    private readonly SteamGameLaunchService _service = new();

    [Fact]
    public void BuildLaunchPreview_WithSteamExe_StartsWithSteamCommand()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ",
            SteamExe: @"C:\Steam\steam.exe",
            ServerAddress: null, ServerPort: 2302, Password: null,
            UseNoLauncher: true, Nickname: "Player1", ExtraArgs: "",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("steam.exe", preview);
        Assert.Contains("-applaunch 221100", preview);
    }

    [Fact]
    public void BuildLaunchPreview_WithoutSteamExe_UsesDayzExe()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ",
            SteamExe: null,
            ServerAddress: null, ServerPort: 2302, Password: null,
            UseNoLauncher: true, Nickname: "Player1", ExtraArgs: "",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("DayZ_x64.exe", preview);
    }

    [Fact]
    public void BuildLaunchPreview_IncludesNoLauncher()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: true,
            Nickname: "", ExtraArgs: "", SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-nolauncher", preview);
    }

    [Fact]
    public void BuildLaunchPreview_ExcludesNoLauncher_WhenFalse()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: false,
            Nickname: "", ExtraArgs: "", SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.DoesNotContain("-nolauncher", preview);
    }

    [Fact]
    public void BuildLaunchPreview_IncludesNickname()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: false,
            Nickname: "Survivor42", ExtraArgs: "", SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-name=Survivor42", preview);
    }

    [Fact]
    public void BuildLaunchPreview_IncludesServerConnect()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null,
            ServerAddress: "192.168.1.100", ServerPort: 2305, Password: null,
            UseNoLauncher: false, Nickname: "", ExtraArgs: "",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-connect=192.168.1.100", preview);
        Assert.Contains("-port=2305", preview);
    }

    [Fact]
    public void BuildLaunchPreview_ExcludesPassword()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null,
            ServerAddress: "1.2.3.4", ServerPort: 2302, Password: "secret123",
            UseNoLauncher: false, Nickname: "", ExtraArgs: "",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.DoesNotContain("secret123", preview);
        Assert.DoesNotContain("-password=", preview);
    }

    [Fact]
    public void BuildLaunchPreview_IncludesModPaths()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: false,
            Nickname: "", ExtraArgs: "",
            SelectedModPaths: new List<string> { @"C:\Mods\@CF", @"C:\Mods\@VPP" });

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-mod=", preview);
        Assert.Contains("@CF", preview);
        Assert.Contains("@VPP", preview);
    }

    [Fact]
    public void BuildLaunchPreview_IncludesExtraArgs()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: false,
            Nickname: "", ExtraArgs: "-nosplash -skipIntro",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-nosplash", preview);
        Assert.Contains("-skipIntro", preview);
    }

    [Fact]
    public void BuildLaunchPreview_QuotedExtraArgs_ParsedCorrectly()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: false,
            Nickname: "", ExtraArgs: @"-mod=""C:\My Mods\@CF""",
            SelectedModPaths: Array.Empty<string>());

        var preview = _service.BuildLaunchPreview(options);

        Assert.Contains("-mod=", preview);
    }

    [Fact]
    public void Launch_InvalidGameRoot_ThrowsInvalidOperation()
    {
        var options = new LaunchOptions(
            GameRoot: @"C:\NonExistentPath\DayZ", SteamExe: null, ServerAddress: null,
            ServerPort: 2302, Password: null, UseNoLauncher: true,
            Nickname: "", ExtraArgs: "", SelectedModPaths: Array.Empty<string>());

        Assert.Throws<InvalidOperationException>(() => _service.Launch(options));
    }
}
