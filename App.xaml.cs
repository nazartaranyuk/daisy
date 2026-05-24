using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;

namespace Daisy;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    public static Compositor? Compositor { get; set; }
    public MainWindow? MainWindowInstance { get; private set; }

    public App()
    {
        InitializeComponent();
        Services = BuildServiceProvider();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        MainWindowInstance = new MainWindow();
        MainWindowInstance.Activate();
    }

    private static IServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ISettingsRepository, JsonSettingsRepository>();
        services.AddSingleton<IServerCacheRepository, JsonServerCacheRepository>();
        services.AddSingleton<IGameDetectionService, SteamGameDetectionService>();
        services.AddSingleton<IGameLaunchService, SteamGameLaunchService>();
        services.AddSingleton<IServerQueryService, ServerQueryService>();
        services.AddSingleton<IModDiscoveryService, FileSystemModDiscoveryService>();
        services.AddSingleton<AppState>();
        services.AddSingleton<PlayViewModel>();
        services.AddSingleton<ServersViewModel>();
        services.AddSingleton<ModsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<ShellViewModel>();
        return services.BuildServiceProvider();
    }
}
