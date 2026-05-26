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
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // Resources must be read here, not in the constructor: Application.Resources is not
        // available yet during the ctor (throws E_UNEXPECTED). The localization service is
        // declared in App.xaml as {StaticResource Loc}; reuse that exact instance for DI so
        // the Settings selector drives the same object the UI binds to. DI is built before
        // the window because MainWindow resolves its view-model from App.Services.
        var localization = (ILocalizationService)Resources["Loc"];
        Services = BuildServiceProvider(localization);

        MainWindowInstance = new MainWindow();
        MainWindowInstance.Activate();
    }

    private static IServiceProvider BuildServiceProvider(ILocalizationService localization)
    {
        var services = new ServiceCollection();
        services.AddSingleton(localization);
        services.AddSingleton<IThemeService, ThemeService>();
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
