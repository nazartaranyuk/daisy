# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build / run

This is a .NET 7 WinUI 3 desktop app (`net7.0-windows10.0.19041.0`, unpackaged — `WindowsPackageType=None`). There is no solution file, no test project, and no git repository — work directly from the `.csproj` at the repo root.

```powershell
dotnet build Daisy.csproj -c Debug
dotnet run  --project Daisy.csproj
dotnet publish Daisy.csproj -c Release -r win-x64 --self-contained false -o publish-latest
```

The `CopyWinUIResourcesToPublishDirectory` MSBuild target (in the csproj) copies `*.xbf` / `*.pri` from `$(TargetDir)` into the publish output — needed because unpackaged WinUI loses XAML binary resources otherwise. Keep it in place when editing the csproj.

`build-diag.log` and `xaml-build-diag.log` at the repo root are stale captures from previous builds, not part of the build itself.

## Architecture

The whole launcher is three files plus one ViewModel:

- `App.xaml` / `App.xaml.cs` — application entry. `App.xaml` carries the entire visual theme (a hand-rolled dark "DayZ" palette of `SolidColorBrush` resources keyed by name) and global `Style` overrides for `Button`, `TextBox`, `PasswordBox`, `ToggleButton`. There is no separate theme dictionary.
- `MainWindow.xaml` / `MainWindow.xaml.cs` — single `Window` with a custom title bar (`ExtendsContentIntoTitleBar` + `SetTitleBar`) and a `NavigationView` showing four sections (`PlaySection`, `ServersSection`, `ModsSection`, `SettingsSection`). Navigation toggles `Visibility` on the four sibling sections — no `Frame` / page navigation. Code-behind is thin: every click handler forwards to `ViewModel`, wrapping calls in try/catch and showing a `ContentDialog` on failure.
- `LauncherViewModel.cs` — ~2500 lines, single `INotifyPropertyChanged` god-object that owns all state and side effects. The file also defines the supporting POCOs at the bottom: `LauncherSettings`, `ServerCache`, `CachedServer`, `SavedServer`, `ServerItem`, `ModItem`. Treat this file as the application core; XAML mostly just binds to its properties.

`MainWindow` constructs `LauncherViewModel` directly and calls `ViewModel.Initialize()` synchronously, then kicks off `EnsurePublicServersLoadedAsync()` from `Root_Loaded` (one-shot, guarded by `_publicServerAutoLoadStarted`). There is no DI container.

### Persistence

State lives under `%LocalAppData%\Daisy\`:
- `settings.json` — `LauncherSettings` (nickname, paths, ports, extra args, selected mod paths, favorite servers)
- `servers-cache.json` — `ServerCache` (last query results, capped at `PublicServerCacheLimit = 12000`)

Settings are loaded once in `Initialize()` → `LoadSettings()` → `ApplySettingsToProperties()`. The UI suspends live updates during apply (`_suspendLiveUpdates`) to avoid feedback loops. `CaptureUiSettings()` pulls UI state back into `_settings` and runs before every save and before each `UpdateLaunchPreview()`.

### Steam / DayZ detection

DayZ Steam AppID is hardcoded as `"221100"` (constant `SteamAppId`). Game and Steam paths are detected via Windows registry + filesystem probing:
- `DetectSteamInstallPath()` reads `HKCU\Software\Valve\Steam` and `HKLM\SOFTWARE\[WOW6432Node\]Valve\Steam`.
- `DetectSteamExe()` falls back to `Program Files (x86)\Steam\steam.exe`.
- `DetectGameRoot()` walks Steam library folders looking for `steamapps\common\DayZ\DayZ_x64.exe`.
- `DetectWorkshopContentPath()` resolves the `!Workshop` symlink inside the game folder to find Steam Workshop mod content.

### Launching the game

`Launch()` prefers `steam.exe -applaunch 221100 <args>` and falls back to running `DayZ_x64.exe` directly if Steam isn't found. `BuildGameArguments()` assembles the `-mod=`, `-connect=`, `-port=`, `-name=`, `-nolauncher`, password, and extra-args list. The `LaunchPreview` string shown in the UI is the same argument list reconstructed without the password — it's recomputed on nearly every property change via `UpdateLaunchPreview()`.

### Mods

`DiscoverMods()` enumerates `@*` directories under both `<GameRoot>\!Workshop` (Steam Workshop links) and the workshop content path. Selection state is persisted as full paths in `LauncherSettings.SelectedModPaths` and reapplied on every `RefreshMods()`. Each `ModItem` has its own `PropertyChanged` subscription (`Mod_PropertyChanged`) — when refreshing, unsubscribe before clearing `_allMods` to avoid leaks (the existing code does this — preserve the pattern).

### Server list

Two backends, with fallback:
1. **DZSA Launcher API** (`https://dayzsalauncher.com/api/v1/launcher/servers/dayz`) via `QueryDzsaPublicServersAsync()` — primary source.
2. **Steam master server** + per-server **Source A2S_INFO** UDP query via `QuerySteamMasterAsync()` and `QueryA2sInfoAsync()` (raw socket protocol implemented in `ParseA2sInfo`) — fallback when DZSA is down. Bounded by `PublicServerFallbackMasterLimit = 1500` / `PublicServerFallbackDetailLimit = 300` and parallelized via `SemaphoreSlim(PublicServerParallelQueries = 24)`.

`Servers` is the master `ObservableCollection`; `VisibleServers` is a paged + filtered view (`ServerPageSize = 50`, filters in `MatchesServerQuickFilters` / `FilterServers`). Favorites survive in `LauncherSettings.FavoriteServers` and are re-hydrated on startup before the public refresh.

### UI quirks worth knowing

- `RootNavigation.DataContext = ViewModel` is set explicitly in the constructor in addition to `root.DataContext` — both are needed because the `NavigationView` lives outside the bound visual tree for some bindings.
- The title bar's drag region is a named `Grid` (`TitleBarDragRegion`) with `LeftInsetColumn` / `RightInsetColumn` that mirror `AppWindowTitleBar.LeftInset` / `RightInset` so the caption buttons don't overlap content.
- `visual-checks/` holds reference screenshots used as manual QA snapshots during UI work — they are not part of the build or any automated check.
