using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class ShellViewModel : INotifyPropertyChanged
{
    private readonly AppState _state;
    private readonly ISettingsRepository _settingsRepo;
    private readonly IGameDetectionService _gameDetection;
    private readonly IGameLaunchService _gameLaunch;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;
    private bool _initialized;

    public PlayViewModel Play { get; }
    public ServersViewModel Servers { get; }
    public ModsViewModel Mods { get; }
    public SettingsViewModel Settings { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ShellViewModel(
        AppState state,
        ISettingsRepository settingsRepo,
        IGameDetectionService gameDetection,
        IGameLaunchService gameLaunch,
        ILocalizationService localization,
        IThemeService theme,
        PlayViewModel play,
        ServersViewModel servers,
        ModsViewModel mods,
        SettingsViewModel settings)
    {
        _state = state;
        _settingsRepo = settingsRepo;
        _gameDetection = gameDetection;
        _gameLaunch = gameLaunch;
        _localization = localization;
        _theme = theme;
        Play = play;
        Servers = servers;
        Mods = mods;
        Settings = settings;

        _state.PropertyChanged += OnStateChanged;
        Mods.PropertyChanged += OnModsChanged;
    }

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AppState.StatusMessage):
                OnPropertyChanged(nameof(StatusMessage));
                break;
            case nameof(AppState.StatusSeverity):
                OnPropertyChanged(nameof(StatusSeverity));
                break;
            case nameof(AppState.GameRoot):
            case nameof(AppState.ServerAddress):
            case nameof(AppState.ServerPortText):
                RaiseShellComputedChanged();
                break;
        }
    }

    private void OnModsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ModsViewModel.SelectedModCount))
            RaiseShellComputedChanged();
    }

    public string StatusMessage => _state.StatusMessage;
    public InfoBarSeverity StatusSeverity => _state.StatusSeverity;

    public string Subtitle
    {
        get
        {
            var hasValidRoot = !string.IsNullOrWhiteSpace(_state.GameRoot) && Directory.Exists(_state.GameRoot);
            var hasServer = !string.IsNullOrWhiteSpace(_state.ServerAddress);
            var modCount = Mods.SelectedModCount;

            if (!hasValidRoot) return "DayZ folder needs attention";
            if (hasServer) return $"Targeting {_state.ServerAddress.Trim()}:{ParsePort(_state.ServerPortText, 2302)}";
            if (modCount > 0) return $"{modCount} selected mod{(modCount == 1 ? string.Empty : "s")} ready";
            return "Session ready for local launch";
        }
    }

    public string LaunchReadinessTitle
    {
        get
        {
            var hasValidRoot = !string.IsNullOrWhiteSpace(_state.GameRoot) && Directory.Exists(_state.GameRoot);
            var hasServer = !string.IsNullOrWhiteSpace(_state.ServerAddress);
            var modCount = Mods.SelectedModCount;

            if (!hasValidRoot) return "Action required";
            if (hasServer && modCount > 0) return "Deployment ready";
            if (hasServer) return "Connection ready";
            if (modCount > 0) return "Loadout ready";
            return "Ready to launch";
        }
    }

    public string ModSelectionSummary
    {
        get
        {
            var count = Mods.SelectedModCount;
            return count > 0
                ? $"{count} mod{(count == 1 ? string.Empty : "s")} active"
                : "No mods selected";
        }
    }

    public IReadOnlyList<ModItem> AllMods => _state.AllMods;

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        LoadSettings();
        Servers.LoadInitialServers();
        Mods.RefreshMods();
    }

    public Task EnsurePublicServersLoadedAsync() => Servers.EnsurePublicServersLoadedAsync();

    // --- Play delegates ---

    public void Launch() => Play.Launch();
    public void ReconnectLastServer() => Play.ReconnectLastServer();
    public void ForgetLastServer() => Play.ForgetLastServer();
    public void LaunchWithoutServer() => Play.LaunchWithoutServer();

    // --- Server delegates ---

    public Task QueryServerAsync() => Servers.QueryServerAsync();
    public Task LoadPublicServersAsync() => Servers.LoadPublicServersAsync();
    public void AddFavorite() => Servers.AddFavorite();
    public void RemoveSelectedServer() => Servers.RemoveSelectedServer();
    public void UseSelectedServerForConnect() => Servers.UseSelectedServerForConnect();

    // --- Mod delegates ---

    public void RefreshMods() => Mods.RefreshMods();
    public void SelectAllMods() => Mods.SelectAllMods();
    public void ClearMods() => Mods.ClearMods();

    // --- Settings actions ---

    public void SaveProfile()
    {
        var s = _state.Settings;
        s.Nickname = _state.Nickname.Trim();
        s.ExtraArgs = _state.ExtraArgs.Trim();
        s.UseNoLauncher = _state.UseNoLauncher;
        s.GameRoot = _state.GameRoot.Trim();
        s.SteamExe = _state.SteamExe.Trim();
        s.ServerAddress = _state.ServerAddress.Trim();
        s.ServerPort = ParsePort(_state.ServerPortText, 2302);
        s.QueryPort = ParsePort(_state.QueryPortText, 27016);
        s.UseBattleEye = _state.UseBattleEye;
        s.Language = _state.Language;
        s.Palette = _state.Palette;
        s.SelectedModPaths = _state.AllMods.Where(m => m.IsSelected).Select(m => m.Path).ToList();
        s.FavoriteServers = _state.Servers
            .Where(srv => srv.IsFavorite)
            .Select(srv => new SavedServer { Name = srv.Name, Address = srv.Address, GamePort = srv.GamePort, QueryPort = srv.QueryPort })
            .ToList();
        _settingsRepo.Save(s);
        _state.SetStatus($"Saved profile to {_settingsRepo.FilePath}");
    }

    public void AutoDetect()
    {
        var detectedRoot = _gameDetection.DetectGameRoot();
        var detectedSteam = _gameDetection.DetectSteamExe();
        if (detectedRoot is not null) _state.GameRoot = detectedRoot;
        if (detectedSteam is not null) _state.SteamExe = detectedSteam;
        Mods.RefreshMods();
        _state.SetStatus("Auto-detect refreshed DayZ and Steam paths.");
    }

    public void LaunchServer(ServerItem server, string password, List<ModItem> requiredMods)
    {
        _state.ServerAddress = server.Address;
        _state.ServerPortText = server.GamePort.ToString();
        _state.QueryAddress = server.Address;
        _state.QueryGamePortText = server.GamePort.ToString();
        _state.QueryPortText = server.QueryPort.ToString();
        _state.Password = password;
        var paths = requiredMods.Select(m => m.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in _state.AllMods)
            mod.IsSelected = paths.Contains(mod.Path);
        Play.Launch();
    }

    public void OpenOfficialLauncher() => _gameLaunch.OpenOfficialLauncher(_state.GameRoot.Trim());
    public void OpenWorkshop() => _gameLaunch.OpenWorkshop();
    public void OpenGameFolder() => _gameLaunch.OpenGameFolder(_state.GameRoot.Trim());
    public void SetStatus(string message, InfoBarSeverity severity = InfoBarSeverity.Informational) =>
        _state.SetStatus(message, severity);

    private void LoadSettings()
    {
        var s = _settingsRepo.Load();
        s.GameRoot = FirstExistingDirectory(s.GameRoot, _gameDetection.DetectGameRoot()) ?? string.Empty;
        s.SteamExe = FirstExistingFile(s.SteamExe, _gameDetection.DetectSteamExe()) ?? string.Empty;
        s.Nickname = string.IsNullOrWhiteSpace(s.Nickname) ? Environment.UserName : s.Nickname;
        s.ServerPort = s.ServerPort <= 0 ? 2302 : s.ServerPort;
        s.QueryPort = s.QueryPort <= 0 ? 27016 : s.QueryPort;
        var loadedLanguage = _localization.AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Code, s.Language, StringComparison.OrdinalIgnoreCase));
        var fallbackLanguage = _localization.AvailableLanguages.FirstOrDefault(language =>
                string.Equals(language.Code, LocalizationService.DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            ?? _localization.AvailableLanguages.FirstOrDefault();
        s.Language = loadedLanguage?.Code ?? fallbackLanguage?.Code ?? LocalizationService.DefaultLanguage;
        _state.Settings = s;

        _state.Language = s.Language;
        _localization.SetLanguage(s.Language);
        _theme.SetPalette(s.Palette);
        _state.Palette = _theme.PaletteKey;
        _state.Nickname = s.Nickname;
        _state.ExtraArgs = s.ExtraArgs;
        _state.UseNoLauncher = s.UseNoLauncher;
        _state.UseBattleEye = s.UseBattleEye;
        _state.ServerAddress = s.ServerAddress;
        _state.ServerPortText = s.ServerPort.ToString();
        _state.QueryAddress = s.ServerAddress;
        _state.QueryGamePortText = s.ServerPort.ToString();
        _state.QueryPortText = s.QueryPort.ToString();
        _state.GameRoot = s.GameRoot;
        _state.SteamExe = s.SteamExe;
        _state.Password = string.Empty;
    }

    private void RaiseShellComputedChanged()
    {
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(LaunchReadinessTitle));
        OnPropertyChanged(nameof(ModSelectionSummary));
    }

    private static string? FirstExistingDirectory(params string?[] paths) =>
        paths.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p));

    private static string? FirstExistingFile(params string?[] paths) =>
        paths.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));

    private static int ParsePort(string text, int fallback) =>
        int.TryParse(text.Trim(), out var port) ? port : fallback;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
