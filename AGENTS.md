# AGENTS.md

## Build / Run

.NET 8 WinUI 3 unpackaged desktop app (`net8.0-windows10.0.19041.0`, `WindowsPackageType=None`).

```
dotnet build Daisy.csproj -c Debug
dotnet run  --project Daisy.csproj
dotnet publish Daisy.csproj -c Release -r win-x64 --self-contained false -o publish-latest
```

There is a `Daisy.sln` but it only references `Daisy.csproj`. Work from the csproj directly.

`AllowUnsafeBlocks` is enabled — used for the A2S UDP query protocol in `ServerQueryService`.

The `CopyWinUIResourcesToPublishDirectory` MSBuild target copies `*.xbf`/`*.pri` into publish output. Required for unpackaged WinUI — do not remove.

Stale build artifacts at repo root: `build-diag.log`, `xaml-build-diag.log`, `xaml.binlog`, `xamlc.err`, `xamlc.out`. Not part of the build.

## Tests

```
dotnet test Daisy.Tests\Daisy.Tests.csproj -c Debug -r win-x64
```

xUnit + Moq. Tests cover Models, ViewModel (with mocked services), `SteamGameLaunchService`, `FileSystemModDiscoveryService`, and `JsonSettingsRepository`. The test project uses temp directories for filesystem tests — no side effects on `%LocalAppData%`.

## Architecture

The app uses **constructor DI** via `Microsoft.Extensions.DependencyInjection`. All services are registered as singletons in `App.xaml.cs:BuildServiceProvider()`.

`MainWindow` resolves `LauncherViewModel` from DI (`App.Services.GetRequiredService<LauncherViewModel>()`). There is no manual construction.

### Key files

| File | Role |
|---|---|
| `App.xaml` | Global theme (DayZ dark palette) + `Style` overrides for Button, TextBox, PasswordBox, ToggleButton. No separate theme dict. |
| `App.xaml.cs` | DI container setup, `IServiceProvider` exposed as `App.Services` |
| `MainWindow.xaml` / `.cs` | Single Window: custom title bar, acrylic/mica backdrop, NavigationView with 4 sections. Section nav is visibility toggling, not Frame navigation. Code-behind forwards to ViewModel wrapped in try/catch → `ContentDialog`. |
| `LauncherViewModel.cs` | ~1224 lines. Core state + side effects. Constructor-injected services. |
| `Models/` | POCOs: `LauncherSettings`, `LaunchOptions`, `ModItem`, `ServerItem`, `ServerModels` |
| `Services/Interfaces/` | `IGameDetectionService`, `IGameLaunchService`, `IModDiscoveryService`, `IServerCacheRepository`, `IServerQueryService`, `ISettingsRepository` |
| `Services/` | Implementations: `SteamGameDetectionService`, `SteamGameLaunchService`, `FileSystemModDiscoveryService`, `JsonServerCacheRepository`, `JsonSettingsRepository`, `ServerQueryService` |

### Data flow

All types use a single `namespace Daisy` (flat namespace, no sub-namespaces for Models/Services).

Settings: `Initialize()` → `LoadSettings()` → `ApplySettingsToProperties()`. UI updates suspended during apply (`_suspendLiveUpdates`). `CaptureUiSettings()` syncs UI back to `_settings` before every save and `UpdateLaunchPreview()`.

Persistence: `%LocalAppData%\Daisy\settings.json` (`LauncherSettings`) and `servers-cache.json` (`ServerCache`, capped at 12000 entries).

### Server list

Primary: DZSA Launcher API (`https://dayzsalauncher.com/api/v1/launcher/servers/dayz`).
Fallback: Steam master server + per-server A2S_INFO UDP queries (raw socket in `ServerQueryService`). Bounded by `PublicServerFallbackMasterLimit=1500` / `PublicServerFallbackDetailLimit=300`, parallelized via `SemaphoreSlim(24)`.

`Servers` (master `ObservableCollection`) → `VisibleServers` (paged+filtered, `ServerPageSize=50`).

### Mods

`DiscoverMods()` scans `@*` dirs under game `\!Workshop` and workshop content path. Each `ModItem` subscribes its own `PropertyChanged`. When refreshing mods, unsubscribe from each before clearing `_allMods` to prevent leaks — the existing code does this; preserve the pattern.

### UI quirks

- `RootNavigation.DataContext = ViewModel` is set explicitly in constructor *in addition to* `root.DataContext`. Both are needed.
- Title bar drag region: `TitleBarDragRegion` Grid with `LeftInsetColumn`/`RightInsetColumn` mirroring `AppWindowTitleBar` insets.
- Section navigation uses composition animations (`AnimateSectionAsync`) with scoped batches. `_isSectionAnimating` guards against concurrent transitions.
- Window tries acrylic backdrop first (`TrySetAcrylicBackdrop`), falls back to Mica.
- `visual-checks/` has reference screenshots for manual QA, not part of build.

## Coding conventions

- Thin code-behind in `MainWindow.xaml.cs`. Forward all logic to ViewModel.
- Wrap ViewModel calls in try/catch in code-behind, show errors via `ContentDialog`.
- `LauncherViewModel` uses `SetField<T>` helper for all property changes (calls `OnPropertyChanged`).
- When a property change should update the launch preview, call `OnLaunchInputsChanged()` from the setter.
- Use `RaiseLauncherSummaryPropertiesChanged()` to batch-notify all computed summary properties.
- `App.xaml` carries all visual resources — no separate ResourceDictionary files.

## Pitfalls

- **CLAUDE.md is stale.** It says .NET 7, no DI, no solution file, ~2500-line ViewModel, POCOs at bottom of ViewModel. All wrong. Trust the csproj and actual file structure.
- `AllowUnsafeBlocks` is required for the A2S protocol code. Do not disable it.
- The `Daisy.WinUI\**` exclusions in the csproj exist to avoid conflicts from a previous project structure. Leave them.
- Windows-only. Registry access for Steam detection. Cannot build or run on Linux/macOS.
