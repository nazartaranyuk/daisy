using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Daisy;

public sealed class LauncherViewModel : INotifyPropertyChanged
{
    private const int PublicServerFallbackMasterLimit = 1500;
    private const int PublicServerFallbackDetailLimit = 300;
    private const int PublicServerParallelQueries = 24;
    private const int ServerPageSize = 50;

    private readonly ISettingsRepository _settingsRepo;
    private readonly IServerCacheRepository _serverCacheRepo;
    private readonly IGameDetectionService _gameDetection;
    private readonly IGameLaunchService _gameLaunch;
    private readonly IServerQueryService _serverQuery;
    private readonly IModDiscoveryService _modDiscovery;

    private readonly ObservableCollection<ModItem> _allMods = new();
    private bool _initialized;
    private bool _publicServerAutoLoadStarted;
    private bool _isLoadingPublicServers;
    private bool _suspendLiveUpdates;
    private LauncherSettings _settings = new();
    private string _nickname = string.Empty;
    private string _extraArgs = string.Empty;
    private bool _useNoLauncher = true;
    private string _serverAddress = string.Empty;
    private string _serverPortText = "2302";
    private string _queryAddress = string.Empty;
    private string _queryGamePortText = "2302";
    private string _queryPortText = "27016";
    private string _password = string.Empty;
    private string _gameRoot = string.Empty;
    private string _steamExe = string.Empty;
    private string _modSearchText = string.Empty;
    private string _serverSearchText = string.Empty;
    private bool _filterThirdPersonServers;
    private bool _filterFirstPersonServers;
    private bool _filterPvpServers;
    private bool _filterPveServers;
    private bool _showEmptyServers = true;
    private string _launchPreview = string.Empty;
    private string _subtitle = "DayZ path not detected";
    private string _modSummary = "0 selected / 0 installed";
    private string _statusMessage = "Ready";
    private InfoBarSeverity _statusSeverity = InfoBarSeverity.Informational;
    private ServerItem? _selectedServer;
    private int _visibleServerTotalCount;
    private List<ServerItem>? _filteredServers;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<ModItem> VisibleMods { get; } = new();
    public ObservableCollection<ServerItem> VisibleServers { get; } = new();
    public ObservableCollection<ServerItem> Servers { get; } = new();

    public LauncherViewModel(
        ISettingsRepository settingsRepo,
        IServerCacheRepository serverCacheRepo,
        IGameDetectionService gameDetection,
        IGameLaunchService gameLaunch,
        IServerQueryService serverQuery,
        IModDiscoveryService modDiscovery)
    {
        _settingsRepo = settingsRepo;
        _serverCacheRepo = serverCacheRepo;
        _gameDetection = gameDetection;
        _gameLaunch = gameLaunch;
        _serverQuery = serverQuery;
        _modDiscovery = modDiscovery;
    }

    public string Nickname
    {
        get => _nickname;
        set { if (SetField(ref _nickname, value)) OnLaunchInputsChanged(); }
    }

    public string ExtraArgs
    {
        get => _extraArgs;
        set { if (SetField(ref _extraArgs, value)) OnLaunchInputsChanged(); }
    }

    public bool UseNoLauncher
    {
        get => _useNoLauncher;
        set { if (SetField(ref _useNoLauncher, value)) OnLaunchInputsChanged(); }
    }

    public string ServerAddress
    {
        get => _serverAddress;
        set { if (SetField(ref _serverAddress, value)) OnLaunchInputsChanged(); }
    }

    public string ServerPortText
    {
        get => _serverPortText;
        set { if (SetField(ref _serverPortText, value)) OnLaunchInputsChanged(); }
    }

    public string QueryAddress
    {
        get => _queryAddress;
        set => SetField(ref _queryAddress, value);
    }

    public string QueryGamePortText
    {
        get => _queryGamePortText;
        set => SetField(ref _queryGamePortText, value);
    }

    public string QueryPortText
    {
        get => _queryPortText;
        set => SetField(ref _queryPortText, value);
    }

    public string Password
    {
        get => _password;
        set { if (SetField(ref _password, value)) UpdateLaunchPreview(); }
    }

    public string GameRoot
    {
        get => _gameRoot;
        set { if (SetField(ref _gameRoot, value)) OnLaunchInputsChanged(); }
    }

    public string SteamExe
    {
        get => _steamExe;
        set { if (SetField(ref _steamExe, value)) OnLaunchInputsChanged(); }
    }

    public string ModSearchText
    {
        get => _modSearchText;
        set { if (SetField(ref _modSearchText, value)) FilterVisibleMods(); }
    }

    public string ServerSearchText
    {
        get => _serverSearchText;
        set
        {
            if (SetField(ref _serverSearchText, value))
                RefreshVisibleServers();
        }
    }

    public bool FilterThirdPersonServers
    {
        get => _filterThirdPersonServers;
        set => SetServerFilter(ref _filterThirdPersonServers, value);
    }

    public bool FilterFirstPersonServers
    {
        get => _filterFirstPersonServers;
        set => SetServerFilter(ref _filterFirstPersonServers, value);
    }

    public bool FilterPvpServers
    {
        get => _filterPvpServers;
        set => SetServerFilter(ref _filterPvpServers, value);
    }

    public bool FilterPveServers
    {
        get => _filterPveServers;
        set => SetServerFilter(ref _filterPveServers, value);
    }

    public bool ShowEmptyServers
    {
        get => _showEmptyServers;
        set => SetServerFilter(ref _showEmptyServers, value);
    }

    public string LaunchPreview
    {
        get => _launchPreview;
        private set => SetField(ref _launchPreview, value);
    }

    public string Subtitle
    {
        get => _subtitle;
        private set => SetField(ref _subtitle, value);
    }

    public string ModSummary
    {
        get => _modSummary;
        private set => SetField(ref _modSummary, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public InfoBarSeverity StatusSeverity
    {
        get => _statusSeverity;
        private set => SetField(ref _statusSeverity, value);
    }

    public bool IsLoadingPublicServers
    {
        get => _isLoadingPublicServers;
        private set
        {
            if (SetField(ref _isLoadingPublicServers, value))
            {
                OnPropertyChanged(nameof(ServerRefreshStateText));
                OnPropertyChanged(nameof(ServerEmptyStateVisibility));
                OnPropertyChanged(nameof(ServerEmptyProgressVisibility));
                OnPropertyChanged(nameof(ServerEmptyStateTitle));
                OnPropertyChanged(nameof(ServerEmptyStateDescription));
            }
        }
    }

    public bool HasValidGameRoot => !string.IsNullOrWhiteSpace(GameRoot) && Directory.Exists(GameRoot);
    public bool HasValidSteamExe => !string.IsNullOrWhiteSpace(SteamExe) && File.Exists(SteamExe);
    public bool HasSelectedServer => !string.IsNullOrWhiteSpace(ServerAddress);
    public bool CanLaunch => HasValidGameRoot;
    public int SelectedModCount => _allMods.Count(m => m.IsSelected);
    public string ProfileSummary => string.IsNullOrWhiteSpace(Nickname) ? "Unnamed survivor" : Nickname;

    public string ActiveServerSummary => HasSelectedServer
        ? $"{ServerAddress}:{ParsePort(ServerPortText, 2302)}"
        : "No server target";

    public string ModSelectionSummary => SelectedModCount > 0
        ? $"{SelectedModCount} mod{(SelectedModCount == 1 ? string.Empty : "s")} active"
        : "No mods selected";

    public string ModInventorySummary => _allMods.Count > 0
        ? $"{SelectedModCount} selected / {_allMods.Count} installed"
        : "No installed mods found";

    public string VisibleModSummary => VisibleMods.Count > 0
        ? $"{VisibleMods.Count} visible"
        : "No visible mods";

    public string ServerCountSummary => Servers.Count > 0
        ? $"{Servers.Count:N0} server{(Servers.Count == 1 ? string.Empty : "s")} listed"
        : "No servers listed";

    public string ServerRefreshStateText => IsLoadingPublicServers ? "Refreshing index..." : "Index ready";

    public string VisibleServerSummary
    {
        get
        {
            if (_visibleServerTotalCount == 0)
                return !HasActiveServerRefinement() ? "No servers to show" : "No matching servers";

            var loaded = VisibleServers.Count;
            return !HasActiveServerRefinement()
                ? $"Showing {loaded:N0} of {_visibleServerTotalCount:N0}"
                : $"Showing {loaded:N0} of {_visibleServerTotalCount:N0} matches";
        }
    }

    public bool HasMoreServers => VisibleServers.Count < _visibleServerTotalCount;

    public Visibility ServerEmptyStateVisibility => (IsLoadingPublicServers && Servers.Count == 0) || _visibleServerTotalCount == 0
        ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ServerEmptyProgressVisibility => IsLoadingPublicServers ? Visibility.Visible : Visibility.Collapsed;

    public string ServerEmptyStateTitle => IsLoadingPublicServers
        ? "Loading public servers"
        : !HasActiveServerRefinement() ? "No servers loaded" : "No matching servers";

    public string ServerEmptyStateDescription => IsLoadingPublicServers
        ? "Fetching the DayZ server index. This can take a few seconds."
        : !HasActiveServerRefinement()
            ? "Load public servers or query a custom endpoint to populate the browser."
            : "Try broader search terms, clear quick filters, or enable Show empty.";

    public string FavoriteServerSummary
    {
        get
        {
            var favorites = Servers.Count(s => s.IsFavorite);
            return favorites > 0
                ? $"{favorites} favorite{(favorites == 1 ? string.Empty : "s")}"
                : "No favorites yet";
        }
    }

    public string SelectedServerSummary => SelectedServer is null
        ? "Select a server to stage direct connect."
        : $"{SelectedServer.Name} at {SelectedServer.Address}:{SelectedServer.GamePort}";

    public string ServerBrowserSubtitle => Servers.Count > 0
        ? "Pick a server tile, query a custom endpoint, then stage it for direct connect."
        : "Load public servers or query a custom endpoint to build your target list.";

    public string SelectedServerName => SelectedServer?.Name ?? "No server selected";
    public string SelectedServerEndpoint => SelectedServer?.EndpointText ?? "No endpoint staged";

    public string SelectedServerMap => SelectedServer is null || string.IsNullOrWhiteSpace(SelectedServer.Map)
        ? "Map unknown" : SelectedServer.Map;

    public string SelectedServerPopulation => SelectedServer?.PlayerText ?? "-";
    public string SelectedServerPing => SelectedServer?.PingText ?? "-";
    public string SelectedServerAccess => SelectedServer?.PasswordText ?? "-";
    public string SelectedServerLastSeen => SelectedServer?.LastSeenText ?? "Not queried";
    public string SelectedServerFavoriteState => SelectedServer?.FavoriteText ?? "No favorite state";
    public string LaunchModeSummary => UseNoLauncher ? "Quick launch mode" : "Official launcher mode";
    public string MissionTitle => HasSelectedServer ? "Direct Connect" : "Local Survival Run";

    public string MissionSubtitle
    {
        get
        {
            if (!HasValidGameRoot) return "Link your DayZ install to arm the launcher.";
            if (HasSelectedServer && SelectedModCount > 0) return $"Deploy to {ActiveServerSummary} with a staged Workshop loadout.";
            if (HasSelectedServer) return $"Deploy straight to {ActiveServerSummary}.";
            if (SelectedModCount > 0) return "Launch locally with your selected Workshop loadout.";
            return "Launch locally, or stage a server and mods for the next run.";
        }
    }

    public string LoadoutReadinessSummary => SelectedModCount > 0 ? "Workshop loadout staged" : "Vanilla run staged";
    public string ServerTargetSummary => HasSelectedServer ? ActiveServerSummary : "No direct-connect target";
    public string GamePathStatus => HasValidGameRoot ? "Game folder ready" : "Game folder required";
    public string SteamPathStatus => HasValidSteamExe ? "Steam detected" : "Steam path optional";
    public string GamePathDisplay => HasValidGameRoot ? GameRoot : "Set the DayZ folder in Settings.";
    public string SteamPathDisplay => HasValidSteamExe ? SteamExe : "Steam is optional when direct launch is available.";

    public string PathReadinessSummary
    {
        get
        {
            if (HasValidGameRoot && HasValidSteamExe) return "All launch paths are ready.";
            if (HasValidGameRoot) return "DayZ is ready. Steam can stay optional for direct launch.";
            return "Set a valid DayZ folder before launching.";
        }
    }

    public string SettingsStorageSummary => _settingsRepo.FilePath;

    public string WorkshopAccessSummary => HasValidGameRoot
        ? "Workshop and local mod discovery are ready for staging."
        : "Set a valid DayZ folder to unlock local mod discovery.";

    public string LaunchReadinessTitle
    {
        get
        {
            if (!HasValidGameRoot) return "Action required";
            if (HasSelectedServer && SelectedModCount > 0) return "Deployment ready";
            if (HasSelectedServer) return "Connection ready";
            if (SelectedModCount > 0) return "Loadout ready";
            return "Ready to launch";
        }
    }

    public string LaunchReadinessDescription
    {
        get
        {
            if (!HasValidGameRoot) return "Point the launcher at a valid DayZ install before launching.";
            if (HasSelectedServer && SelectedModCount > 0) return $"Targeting {ActiveServerSummary} with {SelectedModCount} selected mod{(SelectedModCount == 1 ? string.Empty : "s")}.";
            if (HasSelectedServer) return $"Targeting {ActiveServerSummary} for a clean direct connect.";
            if (SelectedModCount > 0) return $"{SelectedModCount} selected mod{(SelectedModCount == 1 ? string.Empty : "s")} are staged for the next run.";
            return "Local launch is armed. Add a server target or mods if you want a prepared session.";
        }
    }

    public ServerItem? SelectedServer
    {
        get => _selectedServer;
        set
        {
            if (!SetField(ref _selectedServer, value)) return;
            RaiseServerSummaryPropertiesChanged();
            if (value is not null)
            {
                QueryAddress = value.Address;
                QueryGamePortText = value.GamePort.ToString();
                QueryPortText = value.QueryPort.ToString();
            }
        }
    }

    public bool HasLastServer => _settings.LastServer is not null && !string.IsNullOrWhiteSpace(_settings.LastServer.Address);
    public Visibility LastPlayedVisibility => HasLastServer ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmptyPlayVisibility => HasLastServer ? Visibility.Collapsed : Visibility.Visible;

    public string LastServerName => _settings.LastServer?.Name is { Length: > 0 } name
        ? name : (_settings.LastServer?.Address ?? string.Empty);

    public string LastServerEndpoint
    {
        get
        {
            var s = _settings.LastServer;
            return s is null ? string.Empty : $"{s.Address}:{s.GamePort}";
        }
    }

    public string LastServerDetails
    {
        get
        {
            if (_settings.LastServer is null) return string.Empty;
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(_settings.LastServerMap)) parts.Add(_settings.LastServerMap);
            if (_settings.LastServerFirstPersonOnly) parts.Add("1PP");
            if (_settings.LastServerMaxPlayers > 0) parts.Add($"{_settings.LastServerPlayers}/{_settings.LastServerMaxPlayers}");
            if (!string.IsNullOrWhiteSpace(_settings.LastServerVersion)) parts.Add($"v{_settings.LastServerVersion}");
            return string.Join(" · ", parts);
        }
    }

    public string LastConnectedAgo
    {
        get
        {
            if (_settings.LastConnectedAt is not DateTime when) return string.Empty;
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

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        LoadSettings();
        ApplySettingsToProperties();
        LoadServers();
        RefreshMods();
        UpdateLaunchPreview();
    }

    public void SaveProfile() => SaveSettings();

    public void ReconnectLastServer()
    {
        if (_settings.LastServer is not { } last || string.IsNullOrWhiteSpace(last.Address))
            throw new InvalidOperationException("No previous server recorded.");

        ServerAddress = last.Address;
        ServerPortText = last.GamePort.ToString();
        QueryAddress = last.Address;
        QueryGamePortText = last.GamePort.ToString();
        QueryPortText = last.QueryPort.ToString();
        Launch();
    }

    public void ForgetLastServer()
    {
        _settings.LastServer = null;
        _settings.LastConnectedAt = null;
        _settings.LastServerMap = string.Empty;
        _settings.LastServerVersion = string.Empty;
        _settings.LastServerPlayers = 0;
        _settings.LastServerMaxPlayers = 0;
        _settings.LastServerFirstPersonOnly = false;
        SaveSettings();
        RaiseLastServerPropertiesChanged();
        SetStatus("Last server cleared.");
    }

    public void LaunchWithoutServer()
    {
        ServerAddress = string.Empty;
        QueryAddress = string.Empty;
        Launch();
    }

    public void Launch()
    {
        CaptureUiSettings();
        var options = BuildLaunchOptions(includePassword: true);
        var statusMsg = _gameLaunch.Launch(options);
        CaptureLastServer();
        SaveSettings();
        SetStatus(statusMsg);
    }

    public async Task EnsurePublicServersLoadedAsync()
    {
        if (_publicServerAutoLoadStarted) return;
        _publicServerAutoLoadStarted = true;

        try
        {
            await LoadPublicServersAsync(automatic: true);
        }
        catch (Exception ex)
        {
            SetStatus(Servers.Count > 0
                ? $"Using cached server list. Public refresh failed: {ex.Message}"
                : $"Public server list failed: {ex.Message}");
        }
    }

    public async Task QueryServerAsync()
    {
        var address = string.IsNullOrWhiteSpace(QueryAddress) ? ServerAddress.Trim() : QueryAddress.Trim();
        var gamePort = ParsePort(QueryGamePortText, 2302);
        var queryPort = ParsePort(QueryPortText, 27016);

        if (string.IsNullOrWhiteSpace(address))
            throw new InvalidOperationException("Enter a server address first.");

        SetStatus($"Querying {address}:{queryPort}...");

        try
        {
            var server = await _serverQuery.QueryA2sAsync(address, gamePort, queryPort);
            UpsertServer(server);
            QueryAddress = server.Address;
            QueryGamePortText = server.GamePort.ToString();
            QueryPortText = server.QueryPort.ToString();
            SetStatus($"Server online: {server.Name}");
        }
        catch (Exception ex)
        {
            UpsertServer(new ServerItem
            {
                Name = address, Address = address,
                GamePort = gamePort, QueryPort = queryPort,
                Status = "Query failed: " + ex.Message
            });
            throw new InvalidOperationException($"Query failed for {address}:{queryPort}. {ex.Message}", ex);
        }
    }

    public Task LoadPublicServersAsync() => LoadPublicServersAsync(automatic: false);

    private async Task LoadPublicServersAsync(bool automatic)
    {
        if (IsLoadingPublicServers)
        {
            SetStatus("Public server list is already refreshing...");
            return;
        }

        IsLoadingPublicServers = true;

        try
        {
            SetStatus(automatic && Servers.Count > 0
                ? $"Showing {Servers.Count} cached/favorite servers. Refreshing public list..."
                : "Loading public DayZ servers...");

            Exception? dzsaError = null;
            try
            {
                var indexedServers = await _serverQuery.QueryDzsaPublicServersAsync();
                UpsertServers(indexedServers);
                SaveServerCache();
                SetStatus($"Loaded {indexedServers.Count:N0} public servers from DZSA Launcher index. {Servers.Count:N0} total listed.");
                return;
            }
            catch (Exception ex)
            {
                dzsaError = ex;
                SetStatus("DZSA server index unavailable. Trying Steam master server fallback...");
            }

            var endpoints = await _serverQuery.QuerySteamMasterAsync(PublicServerFallbackMasterLimit);
            var selectedEndpoints = endpoints.Take(PublicServerFallbackDetailLimit).ToList();
            var discovered = AddDiscoveredServerPlaceholders(endpoints);

            SetStatus($"Discovered {endpoints.Count:N0} public servers. Querying details for {selectedEndpoints.Count:N0}...");

            var semaphore = new SemaphoreSlim(PublicServerParallelQueries);
            var tasks = selectedEndpoints.Select(async endpoint =>
            {
                await semaphore.WaitAsync();
                try { return await _serverQuery.QueryA2sAsync(endpoint.Address.ToString(), 0, endpoint.Port); }
                catch { return null; }
                finally { semaphore.Release(); }
            });

            var detailedServers = (await Task.WhenAll(tasks))
                .Where(s => s is not null).Cast<ServerItem>().ToList();
            UpsertServers(detailedServers);

            SaveServerCache();
            SetStatus(detailedServers.Count > 0
                ? $"Loaded {detailedServers.Count:N0} detailed public servers from Steam. {Servers.Count:N0} total listed."
                : $"Discovered {discovered:N0} public servers. DZSA failed: {dzsaError!.Message}");
        }
        finally
        {
            IsLoadingPublicServers = false;
        }
    }

    private int AddDiscoveredServerPlaceholders(IEnumerable<IPEndPoint> endpoints)
    {
        var added = 0;
        foreach (var endpoint in endpoints)
        {
            var address = endpoint.Address.ToString();
            if (Servers.Any(s => s.Address.Equals(address, StringComparison.OrdinalIgnoreCase) && s.QueryPort == endpoint.Port))
                continue;

            Servers.Add(new ServerItem
            {
                Name = address, Address = address,
                GamePort = endpoint.Port, QueryPort = endpoint.Port,
                Status = "Discovered", LastSeen = DateTime.Now
            });
            added++;
        }

        if (SelectedServer is null) SelectedServer = Servers.FirstOrDefault();
        RefreshVisibleServers();
        RaiseServerSummaryPropertiesChanged();
        return added;
    }

    public void AddFavorite()
    {
        var selected = SelectedServer;
        if (selected is null)
        {
            var address = QueryAddress.Trim();
            if (string.IsNullOrWhiteSpace(address))
                throw new InvalidOperationException("Query or enter a server before adding it.");

            selected = new ServerItem
            {
                Name = address, Address = address,
                GamePort = ParsePort(QueryGamePortText, 2302),
                QueryPort = ParsePort(QueryPortText, 27016),
                Status = "Favorite"
            };
            UpsertServer(selected);
        }

        selected.IsFavorite = true;
        selected.Status = "Favorite";
        RefreshVisibleServers();
        RaiseServerSummaryPropertiesChanged();
        SaveSettings();
        SetStatus("Favorite saved.");
    }

    public void RemoveSelectedServer()
    {
        if (SelectedServer is null) return;
        Servers.Remove(SelectedServer);
        RefreshVisibleServers();
        SelectedServer = VisibleServers.FirstOrDefault() ?? Servers.FirstOrDefault();
        RaiseServerSummaryPropertiesChanged();
        SaveSettings();
        SetStatus("Server removed.");
    }


    public void UseSelectedServerForConnect()
    {
        if (SelectedServer is null) throw new InvalidOperationException("Select a server first.");
        ServerAddress = SelectedServer.Address;
        ServerPortText = SelectedServer.GamePort.ToString();
        QueryAddress = SelectedServer.Address;
        QueryGamePortText = SelectedServer.GamePort.ToString();
        QueryPortText = SelectedServer.QueryPort.ToString();
        UpdateLaunchPreview();
        SetStatus($"Direct connect target set to {SelectedServer.Address}:{SelectedServer.GamePort}.");
    }

    public void RefreshMods()
    {
        CaptureUiSettings();

        foreach (var mod in _allMods) mod.PropertyChanged -= Mod_PropertyChanged;
        _allMods.Clear();

        var gameRoot = _settings.GameRoot;
        if (string.IsNullOrWhiteSpace(gameRoot) || !Directory.Exists(gameRoot))
        {
            VisibleMods.Clear();
            UpdateModSummary();
            UpdateLaunchPreview();
            SetStatus("Set a valid DayZ folder before scanning mods.");
            return;
        }

        var selected = new HashSet<string>(_settings.SelectedModPaths, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var mod in _modDiscovery.DiscoverMods(gameRoot))
        {
            if (!seen.Add(mod.Path)) continue;
            mod.IsSelected = selected.Contains(mod.Path);
            mod.PropertyChanged += Mod_PropertyChanged;
            _allMods.Add(mod);
        }

        FilterVisibleMods();
        UpdateModSummary();
        UpdateLaunchPreview();
        SetStatus($"Found {_allMods.Count} local mods.");
    }

    public void SelectAllMods()
    {
        foreach (var mod in _allMods) mod.IsSelected = true;
        UpdateModSummary();
        UpdateLaunchPreview();
    }

    public void ClearMods()
    {
        foreach (var mod in _allMods) mod.IsSelected = false;
        UpdateModSummary();
        UpdateLaunchPreview();
    }

    public void AutoDetect()
    {
        GameRoot = _gameDetection.DetectGameRoot() ?? GameRoot;
        SteamExe = _gameDetection.DetectSteamExe() ?? SteamExe;
        RefreshMods();
        UpdateLaunchPreview();
        SetStatus("Auto-detect refreshed DayZ and Steam paths.");
    }

    public void OpenOfficialLauncher()
    {
        CaptureUiSettings();
        _gameLaunch.OpenOfficialLauncher(_settings.GameRoot);
    }

    public void OpenWorkshop() => _gameLaunch.OpenWorkshop();

    public void OpenGameFolder()
    {
        CaptureUiSettings();
        _gameLaunch.OpenGameFolder(_settings.GameRoot);
    }

    public void SetStatus(string message, InfoBarSeverity severity = InfoBarSeverity.Informational)
    {
        StatusMessage = message;
        StatusSeverity = severity;
    }

    private void LoadSettings()
    {
        _settings = _settingsRepo.Load();
        _settings.GameRoot = FirstExistingDirectory(_settings.GameRoot, _gameDetection.DetectGameRoot()) ?? string.Empty;
        _settings.SteamExe = FirstExistingFile(_settings.SteamExe, _gameDetection.DetectSteamExe()) ?? string.Empty;
        _settings.Nickname = string.IsNullOrWhiteSpace(_settings.Nickname) ? Environment.UserName : _settings.Nickname;
        _settings.ServerPort = _settings.ServerPort <= 0 ? 2302 : _settings.ServerPort;
        _settings.QueryPort = _settings.QueryPort <= 0 ? 27016 : _settings.QueryPort;
    }

    private void ApplySettingsToProperties()
    {
        _suspendLiveUpdates = true;
        Nickname = _settings.Nickname;
        ExtraArgs = _settings.ExtraArgs;
        UseNoLauncher = _settings.UseNoLauncher;
        ServerAddress = _settings.ServerAddress;
        ServerPortText = _settings.ServerPort.ToString();
        QueryAddress = _settings.ServerAddress;
        QueryGamePortText = _settings.ServerPort.ToString();
        QueryPortText = _settings.QueryPort.ToString();
        GameRoot = _settings.GameRoot;
        SteamExe = _settings.SteamExe;
        Password = string.Empty;
        _suspendLiveUpdates = false;

        UpdateSubtitle();
        UpdateLaunchPreview();
        RaiseLastServerPropertiesChanged();
    }

    private void CaptureUiSettings()
    {
        _settings.Nickname = Nickname.Trim();
        _settings.ExtraArgs = ExtraArgs.Trim();
        _settings.UseNoLauncher = UseNoLauncher;
        _settings.ServerAddress = ServerAddress.Trim();
        _settings.ServerPort = ParsePort(ServerPortText, 2302);
        _settings.QueryPort = ParsePort(QueryPortText, 27016);
        _settings.GameRoot = GameRoot.Trim();
        _settings.SteamExe = SteamExe.Trim();
        _settings.SelectedModPaths = _allMods.Where(m => m.IsSelected).Select(m => m.Path).ToList();
        _settings.FavoriteServers = Servers
            .Where(s => s.IsFavorite)
            .Select(s => new SavedServer { Name = s.Name, Address = s.Address, GamePort = s.GamePort, QueryPort = s.QueryPort })
            .ToList();
    }

    private void SaveSettings()
    {
        CaptureUiSettings();
        _settingsRepo.Save(_settings);
        SetStatus($"Saved profile to {_settingsRepo.FilePath}");
    }

    private void LoadServers()
    {
        Servers.Clear();
        foreach (var saved in _settings.FavoriteServers)
        {
            if (string.IsNullOrWhiteSpace(saved.Address)) continue;
            Servers.Add(new ServerItem
            {
                Name = string.IsNullOrWhiteSpace(saved.Name) ? saved.Address : saved.Name,
                Address = saved.Address,
                GamePort = saved.GamePort <= 0 ? 2302 : saved.GamePort,
                QueryPort = saved.QueryPort <= 0 ? 27016 : saved.QueryPort,
                IsFavorite = true, Status = "Favorite"
            });
        }

        LoadCachedPublicServers();
        RefreshVisibleServers();
        RaiseServerSummaryPropertiesChanged();
    }

    private void LoadCachedPublicServers()
    {
        try
        {
            var cache = _serverCacheRepo.Load();
            if (cache?.Servers is null) return;

            foreach (var cached in cache.Servers)
            {
                if (string.IsNullOrWhiteSpace(cached.Address)) continue;
                if (Servers.Any(s => s.Address.Equals(cached.Address, StringComparison.OrdinalIgnoreCase) && s.QueryPort == cached.QueryPort))
                    continue;

                Servers.Add(new ServerItem
                {
                    Name = string.IsNullOrWhiteSpace(cached.Name) ? cached.Address : cached.Name,
                    Address = cached.Address,
                    GamePort = cached.GamePort <= 0 ? cached.QueryPort : cached.GamePort,
                    QueryPort = cached.QueryPort <= 0 ? cached.GamePort : cached.QueryPort,
                    Map = cached.Map, Players = cached.Players, MaxPlayers = cached.MaxPlayers,
                    PingMs = cached.PingMs, RequiresPassword = cached.RequiresPassword,
                    FirstPersonOnly = cached.FirstPersonOnly, IsPvp = cached.IsPvp, IsPve = cached.IsPve,
                    Version = cached.Version, LastSeen = cached.LastSeen,
                    Status = string.IsNullOrWhiteSpace(cached.Status) ? "Cached" : cached.Status
                });
            }

            if (SelectedServer is null) SelectedServer = Servers.FirstOrDefault();
        }
        catch { }
    }

    private void SaveServerCache() => _serverCacheRepo.Save(Servers);

    private void CaptureLastServer()
    {
        var address = _settings.ServerAddress;
        if (string.IsNullOrWhiteSpace(address)) return;

        var match = Servers.FirstOrDefault(s =>
            string.Equals(s.Address, address, StringComparison.OrdinalIgnoreCase)
            && s.GamePort == _settings.ServerPort);

        _settings.LastServer = new SavedServer
        {
            Name = match?.Name is { Length: > 0 } n ? n : address,
            Address = address, GamePort = _settings.ServerPort, QueryPort = _settings.QueryPort
        };
        _settings.LastConnectedAt = DateTime.UtcNow;
        _settings.LastServerMap = match?.Map ?? string.Empty;
        _settings.LastServerVersion = match?.Version ?? string.Empty;
        _settings.LastServerPlayers = match?.Players ?? 0;
        _settings.LastServerMaxPlayers = match?.MaxPlayers ?? 0;
        _settings.LastServerFirstPersonOnly = match?.FirstPersonOnly ?? false;

        RaiseLastServerPropertiesChanged();
    }

    private void RaiseLastServerPropertiesChanged()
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

    private void OnLaunchInputsChanged()
    {
        if (_suspendLiveUpdates) return;
        UpdateSubtitle();
        UpdateLaunchPreview();
    }

    private void UpdateSubtitle()
    {
        if (!HasValidGameRoot) { Subtitle = "DayZ folder needs attention"; return; }
        if (HasSelectedServer) { Subtitle = $"Targeting {ActiveServerSummary}"; return; }
        if (SelectedModCount > 0) { Subtitle = $"{SelectedModCount} selected mod{(SelectedModCount == 1 ? string.Empty : "s")} ready"; return; }
        Subtitle = "Session ready for local launch";
    }

    private void UpdateLaunchPreview()
    {
        if (_suspendLiveUpdates) return;
        CaptureUiSettings();
        LaunchPreview = _gameLaunch.BuildLaunchPreview(BuildLaunchOptions(includePassword: false));
        UpdateSubtitle();
        UpdateModSummary();
        RaiseLauncherSummaryPropertiesChanged();
    }

    private void UpdateModSummary()
    {
        var selected = _allMods.Count(m => m.IsSelected);
        ModSummary = $"{selected} selected / {_allMods.Count} installed";
        OnPropertyChanged(nameof(SelectedModCount));
        OnPropertyChanged(nameof(ModSelectionSummary));
        OnPropertyChanged(nameof(ModInventorySummary));
        OnPropertyChanged(nameof(VisibleModSummary));
        OnPropertyChanged(nameof(LaunchReadinessTitle));
        OnPropertyChanged(nameof(LaunchReadinessDescription));
        OnPropertyChanged(nameof(Subtitle));
    }

    private void FilterVisibleMods()
    {
        VisibleMods.Clear();
        var query = ModSearchText.Trim();
        foreach (var mod in _allMods.Where(m =>
            string.IsNullOrWhiteSpace(query)
            || m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || m.Source.Contains(query, StringComparison.OrdinalIgnoreCase)
            || m.Path.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            VisibleMods.Add(mod);
        }
        OnPropertyChanged(nameof(VisibleModSummary));
    }

    private void RefreshVisibleServers()
    {
        _filteredServers = FilterServers().ToList();
        _visibleServerTotalCount = _filteredServers.Count;

        VisibleServers.Clear();
        foreach (var server in _filteredServers.Take(ServerPageSize))
            VisibleServers.Add(server);

        OnPropertyChanged(nameof(VisibleServerSummary));
        OnPropertyChanged(nameof(HasMoreServers));
        OnPropertyChanged(nameof(ServerEmptyStateVisibility));
        OnPropertyChanged(nameof(ServerEmptyProgressVisibility));
        OnPropertyChanged(nameof(ServerEmptyStateTitle));
        OnPropertyChanged(nameof(ServerEmptyStateDescription));
    }

    public void LoadMoreServers()
    {
        if (_filteredServers is null || !HasMoreServers) return;
        var already = VisibleServers.Count;
        foreach (var server in _filteredServers.Skip(already).Take(ServerPageSize))
            VisibleServers.Add(server);
        OnPropertyChanged(nameof(VisibleServerSummary));
        OnPropertyChanged(nameof(HasMoreServers));
    }

    private void SetServerFilter(ref bool field, bool value)
    {
        if (!SetField(ref field, value)) return;
        RefreshVisibleServers();
    }

    private IEnumerable<ServerItem> FilterServers()
    {
        var terms = ServerSearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return Servers.Where(s => MatchesServerQuickFilters(s) && (terms.Length == 0 || terms.All(t => ServerMatchesSearch(s, t))));
    }

    private bool MatchesServerQuickFilters(ServerItem server)
    {
        if (!ShowEmptyServers && server.Players <= 0) return false;
        if ((FilterFirstPersonServers || FilterThirdPersonServers)
            && !((FilterFirstPersonServers && server.FirstPersonOnly) || (FilterThirdPersonServers && !server.FirstPersonOnly)))
            return false;
        if ((FilterPvpServers || FilterPveServers)
            && !((FilterPvpServers && server.IsPvp) || (FilterPveServers && server.IsPve)))
            return false;
        return true;
    }

    private bool HasActiveServerRefinement() =>
        !string.IsNullOrWhiteSpace(ServerSearchText)
        || FilterThirdPersonServers || FilterFirstPersonServers
        || FilterPvpServers || FilterPveServers || !ShowEmptyServers;

    private static bool ServerMatchesSearch(ServerItem server, string term) =>
        server.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Address.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.EndpointText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.QueryEndpointText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Map.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Version.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Status.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.PerspectiveText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.PlayStyleText.Contains(term, StringComparison.OrdinalIgnoreCase);

    private void Mod_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModItem.IsSelected))
        {
            UpdateModSummary();
            UpdateLaunchPreview();
        }
    }

    private void RaiseLauncherSummaryPropertiesChanged()
    {
        OnPropertyChanged(nameof(HasValidGameRoot));
        OnPropertyChanged(nameof(HasValidSteamExe));
        OnPropertyChanged(nameof(HasSelectedServer));
        OnPropertyChanged(nameof(CanLaunch));
        OnPropertyChanged(nameof(SelectedModCount));
        OnPropertyChanged(nameof(ProfileSummary));
        OnPropertyChanged(nameof(ActiveServerSummary));
        OnPropertyChanged(nameof(ModSelectionSummary));
        OnPropertyChanged(nameof(ModInventorySummary));
        OnPropertyChanged(nameof(VisibleModSummary));
        OnPropertyChanged(nameof(LaunchModeSummary));
        OnPropertyChanged(nameof(MissionTitle));
        OnPropertyChanged(nameof(MissionSubtitle));
        OnPropertyChanged(nameof(LoadoutReadinessSummary));
        OnPropertyChanged(nameof(ServerTargetSummary));
        OnPropertyChanged(nameof(GamePathStatus));
        OnPropertyChanged(nameof(SteamPathStatus));
        OnPropertyChanged(nameof(GamePathDisplay));
        OnPropertyChanged(nameof(SteamPathDisplay));
        OnPropertyChanged(nameof(PathReadinessSummary));
        OnPropertyChanged(nameof(SettingsStorageSummary));
        OnPropertyChanged(nameof(WorkshopAccessSummary));
        OnPropertyChanged(nameof(LaunchReadinessTitle));
        OnPropertyChanged(nameof(LaunchReadinessDescription));
        OnPropertyChanged(nameof(SelectedServerSummary));
        RaiseServerSummaryPropertiesChanged();
    }

    private void RaiseServerSummaryPropertiesChanged()
    {
        OnPropertyChanged(nameof(ServerCountSummary));
        OnPropertyChanged(nameof(ServerRefreshStateText));
        OnPropertyChanged(nameof(VisibleServerSummary));
        OnPropertyChanged(nameof(HasMoreServers));
        OnPropertyChanged(nameof(ServerEmptyStateVisibility));
        OnPropertyChanged(nameof(ServerEmptyProgressVisibility));
        OnPropertyChanged(nameof(ServerEmptyStateTitle));
        OnPropertyChanged(nameof(ServerEmptyStateDescription));
        OnPropertyChanged(nameof(FavoriteServerSummary));
        OnPropertyChanged(nameof(SelectedServerSummary));
        OnPropertyChanged(nameof(ServerBrowserSubtitle));
        OnPropertyChanged(nameof(SelectedServerName));
        OnPropertyChanged(nameof(SelectedServerEndpoint));
        OnPropertyChanged(nameof(SelectedServerMap));
        OnPropertyChanged(nameof(SelectedServerPopulation));
        OnPropertyChanged(nameof(SelectedServerPing));
        OnPropertyChanged(nameof(SelectedServerAccess));
        OnPropertyChanged(nameof(SelectedServerLastSeen));
        OnPropertyChanged(nameof(SelectedServerFavoriteState));
    }

    private void UpsertServer(ServerItem server, bool selectServer = true)
    {
        var existing = Servers.FirstOrDefault(s =>
            s.Address.Equals(server.Address, StringComparison.OrdinalIgnoreCase)
            && s.QueryPort == server.QueryPort);

        if (existing is null)
        {
            Servers.Add(server);
            if (selectServer || SelectedServer is null) SelectedServer = server;
            RefreshVisibleServers();
            RaiseServerSummaryPropertiesChanged();
            return;
        }

        UpdateServerDetails(existing, server);
        if (selectServer) SelectedServer = existing;
        RefreshVisibleServers();
        RaiseServerSummaryPropertiesChanged();
    }

    private void UpsertServers(IEnumerable<ServerItem> servers)
    {
        var existingByEndpoint = Servers
            .Where(s => !string.IsNullOrWhiteSpace(s.Address))
            .GroupBy(s => GetServerKey(s.Address, s.QueryPort), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var server in servers)
        {
            var key = GetServerKey(server.Address, server.QueryPort);
            if (existingByEndpoint.TryGetValue(key, out var existing))
            {
                UpdateServerDetails(existing, server);
                continue;
            }
            Servers.Add(server);
            existingByEndpoint[key] = server;
            if (SelectedServer is null) SelectedServer = server;
        }

        RefreshVisibleServers();
        RaiseServerSummaryPropertiesChanged();
    }

    private static void UpdateServerDetails(ServerItem existing, ServerItem server)
    {
        var keepFavorite = existing.IsFavorite || server.IsFavorite;
        existing.Name = server.Name;
        existing.Address = server.Address;
        existing.GamePort = server.GamePort;
        existing.QueryPort = server.QueryPort;
        existing.Map = server.Map;
        existing.Players = server.Players;
        existing.MaxPlayers = server.MaxPlayers;
        existing.PingMs = server.PingMs;
        existing.RequiresPassword = server.RequiresPassword;
        existing.FirstPersonOnly = server.FirstPersonOnly;
        existing.IsPvp = server.IsPvp;
        existing.IsPve = server.IsPve;
        existing.Version = server.Version;
        existing.Status = server.Status;
        existing.LastSeen = server.LastSeen;
        existing.IsFavorite = keepFavorite;
    }

    private static string GetServerKey(string address, int queryPort) => $"{address.Trim()}:{queryPort}";

    private LaunchOptions BuildLaunchOptions(bool includePassword) => new(
        GameRoot: _settings.GameRoot,
        SteamExe: string.IsNullOrWhiteSpace(_settings.SteamExe) ? null : _settings.SteamExe,
        ServerAddress: string.IsNullOrWhiteSpace(_settings.ServerAddress) ? null : _settings.ServerAddress,
        ServerPort: _settings.ServerPort,
        Password: includePassword ? Password : null,
        UseNoLauncher: _settings.UseNoLauncher,
        UseBattleEye: _settings.UseBattleEye,
        Nickname: _settings.Nickname,
        ExtraArgs: _settings.ExtraArgs,
        SelectedModPaths: _allMods.Where(m => m.IsSelected).Select(m => m.Path).ToList()
    );

    private static string? FirstExistingDirectory(params string?[] paths) =>
        paths.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p));

    private static string? FirstExistingFile(params string?[] paths) =>
        paths.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));

    private static int ParsePort(string text, int fallback) =>
        int.TryParse(text.Trim(), out var port) ? port : fallback;

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
