using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class PlayViewModel : INotifyPropertyChanged
{
    private readonly AppState _state;
    private readonly IGameLaunchService _gameLaunch;
    private readonly ISettingsRepository _settingsRepo;

    public event PropertyChangedEventHandler? PropertyChanged;

    public PlayViewModel(AppState state, IGameLaunchService gameLaunch, ISettingsRepository settingsRepo)
    {
        _state = state;
        _gameLaunch = gameLaunch;
        _settingsRepo = settingsRepo;
        _state.PropertyChanged += OnStateChanged;
    }

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppState.GameRoot))
            OnPropertyChanged(nameof(CanLaunch));

        if (e.PropertyName is nameof(AppState.Settings))
        {
            RaiseLastServerChanged();
            RefreshFavorites();
        }
    }

    // --- Quick connect by IP ---

    private string _quickConnectAddress = string.Empty;
    public string QuickConnectAddress
    {
        get => _quickConnectAddress;
        set { if (_quickConnectAddress != value) { _quickConnectAddress = value; OnPropertyChanged(); } }
    }

    public void QuickConnect()
    {
        var raw = QuickConnectAddress.Trim();
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("Enter a server address (IP or IP:port).");

        // Accept "host" or "host:gamePort".
        var host = raw;
        var port = 2302;
        var colon = raw.LastIndexOf(':');
        if (colon > 0)
        {
            host = raw[..colon].Trim();
            port = ParsePort(raw[(colon + 1)..], 2302);
        }

        ConnectTo(host, port, 27016);
    }

    // --- Favorites quick-launch row ---

    public ObservableCollection<SavedServer> Favorites { get; } = new();
    public bool HasFavorites => Favorites.Count > 0;
    public Visibility FavoritesVisibility => HasFavorites ? Visibility.Visible : Visibility.Collapsed;

    public void RefreshFavorites()
    {
        Favorites.Clear();
        foreach (var fav in _state.Settings.FavoriteServers)
            Favorites.Add(fav);
        OnPropertyChanged(nameof(HasFavorites));
        OnPropertyChanged(nameof(FavoritesVisibility));
    }

    public void ConnectFavorite(SavedServer server)
    {
        if (server is null || string.IsNullOrWhiteSpace(server.Address)) return;
        ConnectTo(server.Address, server.GamePort, server.QueryPort);
    }

    private void ConnectTo(string address, int gamePort, int queryPort)
    {
        _state.ServerAddress = address;
        _state.ServerPortText = gamePort.ToString();
        _state.QueryAddress = address;
        _state.QueryGamePortText = gamePort.ToString();
        _state.QueryPortText = queryPort.ToString();
        Launch();
    }

    public bool CanLaunch => !string.IsNullOrWhiteSpace(_state.GameRoot) && Directory.Exists(_state.GameRoot);
    public bool HasLastServer => _state.Settings.LastServer is { Address.Length: > 0 };
    public Visibility LastPlayedVisibility => HasLastServer ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmptyPlayVisibility => HasLastServer ? Visibility.Collapsed : Visibility.Visible;

    public string LastServerName => _state.Settings.LastServer?.Name is { Length: > 0 } name
        ? name : (_state.Settings.LastServer?.Address ?? string.Empty);

    public string LastServerEndpoint
    {
        get
        {
            var s = _state.Settings.LastServer;
            return s is null ? string.Empty : $"{s.Address}:{s.GamePort}";
        }
    }

    public string LastServerDetails
    {
        get
        {
            var settings = _state.Settings;
            if (settings.LastServer is null) return string.Empty;
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(settings.LastServerMap)) parts.Add(settings.LastServerMap);
            if (settings.LastServerFirstPersonOnly) parts.Add("1PP");
            if (settings.LastServerMaxPlayers > 0) parts.Add($"{settings.LastServerPlayers}/{settings.LastServerMaxPlayers}");
            if (!string.IsNullOrWhiteSpace(settings.LastServerVersion)) parts.Add($"v{settings.LastServerVersion}");
            return string.Join(" · ", parts);
        }
    }

    public string LastConnectedAgo
    {
        get
        {
            if (_state.Settings.LastConnectedAt is not DateTime when) return string.Empty;
            var delta = DateTime.UtcNow - when;
            if (delta.TotalSeconds < 60) return "just now";
            if (delta.TotalMinutes < 60) return $"{(int)delta.TotalMinutes} min ago";
            if (delta.TotalHours < 24) return $"{(int)delta.TotalHours} h ago";
            if (delta.TotalDays < 7) return $"{(int)delta.TotalDays} d ago";
            return when.ToLocalTime().ToString("yyyy-MM-dd");
        }
    }

    public string LastPlayedLabel
    {
        get
        {
            var ago = LastConnectedAgo;
            return string.IsNullOrEmpty(ago) ? string.Empty : $"Last played: {ago}";
        }
    }

    public void Launch()
    {
        SyncSettingsFromState();

        var battleEyeWithoutSteam = _state.UseBattleEye
            && (string.IsNullOrWhiteSpace(_state.SteamExe) || !File.Exists(_state.SteamExe));

        var statusMsg = _gameLaunch.Launch(BuildLaunchOptions(includePassword: true));
        CaptureLastServer();
        _settingsRepo.Save(_state.Settings);

        if (battleEyeWithoutSteam)
            _state.SetStatus("Launched directly — BattlEye requires Steam to work reliably. Set Steam path in Settings.", InfoBarSeverity.Warning);
        else
            _state.SetStatus(statusMsg);
    }

    public void ReconnectLastServer()
    {
        if (_state.Settings.LastServer is not { } last || string.IsNullOrWhiteSpace(last.Address))
            throw new InvalidOperationException("No previous server recorded.");

        _state.ServerAddress = last.Address;
        _state.ServerPortText = last.GamePort.ToString();
        _state.QueryAddress = last.Address;
        _state.QueryGamePortText = last.GamePort.ToString();
        _state.QueryPortText = last.QueryPort.ToString();
        Launch();
    }

    public void ForgetLastServer()
    {
        var s = _state.Settings;
        s.LastServer = null;
        s.LastConnectedAt = null;
        s.LastServerMap = string.Empty;
        s.LastServerVersion = string.Empty;
        s.LastServerPlayers = 0;
        s.LastServerMaxPlayers = 0;
        s.LastServerFirstPersonOnly = false;
        _settingsRepo.Save(s);
        RaiseLastServerChanged();
        _state.SetStatus("Last server cleared.");
    }

    public void LaunchWithoutServer()
    {
        _state.ServerAddress = string.Empty;
        _state.QueryAddress = string.Empty;
        Launch();
    }

    private void SyncSettingsFromState()
    {
        var s = _state.Settings;
        s.Nickname = _state.Nickname.Trim();
        s.ExtraArgs = _state.ExtraArgs.Trim();
        s.UseNoLauncher = _state.UseNoLauncher;
        s.UseBattleEye = _state.UseBattleEye;
        s.ServerAddress = _state.ServerAddress.Trim();
        s.ServerPort = ParsePort(_state.ServerPortText, 2302);
        s.QueryPort = ParsePort(_state.QueryPortText, 27016);
        s.GameRoot = _state.GameRoot.Trim();
        s.SteamExe = _state.SteamExe.Trim();
        s.SelectedModPaths = _state.AllMods.Where(m => m.IsSelected).Select(m => m.Path).ToList();
        s.FavoriteServers = _state.Servers
            .Where(srv => srv.IsFavorite)
            .Select(srv => new SavedServer { Name = srv.Name, Address = srv.Address, GamePort = srv.GamePort, QueryPort = srv.QueryPort })
            .ToList();
    }

    private void CaptureLastServer()
    {
        var address = _state.Settings.ServerAddress;
        if (string.IsNullOrWhiteSpace(address)) return;

        var match = _state.Servers.FirstOrDefault(s =>
            string.Equals(s.Address, address, StringComparison.OrdinalIgnoreCase)
            && s.GamePort == _state.Settings.ServerPort);

        var s = _state.Settings;
        s.LastServer = new SavedServer
        {
            Name = match?.Name is { Length: > 0 } n ? n : address,
            Address = address, GamePort = s.ServerPort, QueryPort = s.QueryPort
        };
        s.LastConnectedAt = DateTime.UtcNow;
        s.LastServerMap = match?.Map ?? string.Empty;
        s.LastServerVersion = match?.Version ?? string.Empty;
        s.LastServerPlayers = match?.Players ?? 0;
        s.LastServerMaxPlayers = match?.MaxPlayers ?? 0;
        s.LastServerFirstPersonOnly = match?.FirstPersonOnly ?? false;

        RaiseLastServerChanged();
    }

    private LaunchOptions BuildLaunchOptions(bool includePassword)
    {
        var s = _state.Settings;
        return new LaunchOptions(
            GameRoot: s.GameRoot,
            SteamExe: string.IsNullOrWhiteSpace(s.SteamExe) ? null : s.SteamExe,
            ServerAddress: string.IsNullOrWhiteSpace(s.ServerAddress) ? null : s.ServerAddress,
            ServerPort: s.ServerPort,
            Password: includePassword ? _state.Password : null,
            UseNoLauncher: s.UseNoLauncher,
            UseBattleEye: s.UseBattleEye,
            Nickname: s.Nickname,
            ExtraArgs: s.ExtraArgs,
            SelectedModPaths: _state.AllMods.Where(m => m.IsSelected).Select(m => m.Path).ToList()
        );
    }

    private void RaiseLastServerChanged()
    {
        OnPropertyChanged(nameof(HasLastServer));
        OnPropertyChanged(nameof(LastPlayedVisibility));
        OnPropertyChanged(nameof(EmptyPlayVisibility));
        OnPropertyChanged(nameof(LastServerName));
        OnPropertyChanged(nameof(LastServerEndpoint));
        OnPropertyChanged(nameof(LastServerDetails));
        OnPropertyChanged(nameof(LastConnectedAgo));
        OnPropertyChanged(nameof(LastPlayedLabel));
    }

    private static int ParsePort(string text, int fallback) =>
        int.TryParse(text.Trim(), out var port) ? port : fallback;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
