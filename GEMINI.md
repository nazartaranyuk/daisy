# Daisy - DayZ Launcher

Daisy is a lightweight, high-performance, unpackaged WinUI 3 launcher for DayZ. It focuses on speed and simplicity while providing essential features like server browsing, mod management, and quick game launching.

## Project Overview

- **Technologies:** C#, .NET 8.0, WinUI 3, Windows App SDK.
- **Architecture:** Centralized MVVM-ish architecture with a single "god-object" ViewModel (`LauncherViewModel.cs`) handling state and side effects.
- **UI:** Custom dark theme inspired by DayZ, featuring a custom title bar and navigation-based section switching.
- **Data Persistence:** Settings and server caches are stored in `%LocalAppData%\Daisy\`.

## Building and Running

The project is an unpackaged Windows application (`WindowsPackageType=None`).

### Prerequisites
- .NET 8.0 SDK
- Windows 10/11 (Targeting 10.0.19041.0)

### Key Commands
- **Build:** `dotnet build Daisy.csproj -c Debug`
- **Run:** `dotnet run --project Daisy.csproj`
- **Publish:** `dotnet publish Daisy.csproj -c Release -r win-x64 --self-contained false -o publish-latest`

*Note: The `CopyWinUIResourcesToPublishDirectory` target in the `.csproj` ensures XAML binary resources (`.xbf`, `.pri`) are correctly copied to the output directory during publishing.*

## Project Structure

- `App.xaml` / `App.xaml.cs`: Application entry point and global theme/styles.
- `MainWindow.xaml` / `MainWindow.xaml.cs`: Main window with `NavigationView` for section switching. Code-behind is thin, delegating logic to the ViewModel.
- `LauncherViewModel.cs`: The core of the application. Manages:
    - **Settings:** Loading/saving `settings.json`.
    - **Game Detection:** Registry and filesystem probing for Steam and DayZ.
    - **Mods:** Discovery and selection state management.
    - **Servers:** Querying via DZSA API and Steam A2S protocol.
    - **Launching:** Constructing arguments and executing the game.
- `visual-checks/`: Reference screenshots for manual UI verification.

## Development Conventions

- **Thin Code-behind:** Keep `MainWindow.xaml.cs` minimal. Forward UI events to `LauncherViewModel` methods.
- **Error Handling:** Wrap ViewModel calls in `MainWindow` with try/catch and use `ShowDialogAsync` for user feedback.
- **MVVM Pattern:** Stick to the established pattern of binding UI elements directly to `LauncherViewModel` properties.
- **Resource Cleanup:** When refreshing lists (like mods), ensure event subscriptions are cleared to prevent memory leaks.
- **No Solution Dependencies:** While a `.sln` exists, development is primarily focused on the `.csproj` at the root.

## Persistence Details

- **Path:** `%LocalAppData%\Daisy\`
- **Files:**
    - `settings.json`: Stores `LauncherSettings` (nickname, paths, selected mods, favorites).
    - `servers-cache.json`: Stores `ServerCache` (cached public server results).
