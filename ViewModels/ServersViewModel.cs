using Microsoft.UI.Xaml;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Daisy;

public sealed class ServersViewModel : INotifyPropertyChanged
{
    private const int PublicServerFallbackMasterLimit = 1500;
    private const int PublicServerFallbackDetailLimit = 300;
    private const int PublicServerParallelQueries = 24;
    private const int ServerPageSize = 50;

    private readonly AppState _state;
    private readonly IServerQueryService _serverQuery;
    private readonly IServerCacheRepository _serverCacheRepo;
    private readonly ISettingsRepository _settingsRepo;

    private bool _publicServerAutoLoadStarted;
    private bool _isLoadingPublicServers;
    private string _serverSearchText = string.Empty;
    private bool _filterThirdPersonServers;
    private bool _filterFirstPersonServers;
    private bool _filterPvpServers;
    private bool _filterPveServers;
    private bool _showEmptyServers = true;
    private ServerItem? _selectedServer;
    private int _visibleServerTotalCount;
    private List<ServerItem>? _filteredServers;

    public ObservableCollection<ServerItem> VisibleServers { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public ServersViewModel(AppState state, IServerQueryService serverQuery, IServerCacheRepository serverCacheRepo, ISettingsRepository settingsRepo)
    {
        _state = state;
        _serverQuery = serverQuery;
        _serverCacheRepo = serverCacheRepo;
        _settingsRepo = settingsRepo;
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

    public bool IsLoadingPublicServers
    {
        get => _isLoadingPublicServers;
        private set
        {
            if (SetField(ref _isLoadingPublicServers, value))
                RaiseEmptyStateChanged();
        }
    }

    public ServerItem? SelectedServer
    {
        get => _selectedServer;
        set
        {
            if (!SetField(ref _selectedServer, value)) return;
            RaiseServerDetailChanged();
            if (value is not null)
            {
                _state.QueryAddress = value.Address;
                _state.QueryGamePortText = value.GamePort.ToString();
                _state.QueryPortText = value.QueryPort.ToString();
            }
        }
    }

    public string ServerCountSummary => _state.Servers.Count > 0
        ? $"{_state.Servers.Count:N0} server{(_state.Servers.Count == 1 ? string.Empty : "s")} listed"
        : "No servers listed";

    public string ServerRefreshStateText => IsLoadingPublicServers ? "Refreshing index..." : "Index ready";

    public string VisibleServerSummary
    {
        get
        {
            if (_visibleServerTotalCount == 0)
                return !HasActiveRefinement() ? "No servers to show" : "No matching servers";
            var loaded = VisibleServers.Count;
            return !HasActiveRefinement()
                ? $"Showing {loaded:N0} of {_visibleServerTotalCount:N0}"
                : $"Showing {loaded:N0} of {_visibleServerTotalCount:N0} matches";
        }
    }

    public bool HasMoreServers => VisibleServers.Count < _visibleServerTotalCount;

    public Visibility ServerEmptyStateVisibility =>
        (IsLoadingPublicServers && _state.Servers.Count == 0) || _visibleServerTotalCount == 0
            ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ServerEmptyProgressVisibility =>
        IsLoadingPublicServers ? Visibility.Visible : Visibility.Collapsed;

    public string ServerEmptyStateTitle => IsLoadingPublicServers
        ? "Loading public servers"
        : !HasActiveRefinement() ? "No servers loaded" : "No matching servers";

    public string ServerEmptyStateDescription => IsLoadingPublicServers
        ? "Fetching the DayZ server index. This can take a few seconds."
        : !HasActiveRefinement()
            ? "Load public servers or query a custom endpoint to populate the browser."
            : "Try broader search terms, clear quick filters, or enable Show empty.";

    public string FavoriteServerSummary
    {
        get
        {
            var favorites = _state.Servers.Count(s => s.IsFavorite);
            return favorites > 0
                ? $"{favorites} favorite{(favorites == 1 ? string.Empty : "s")}"
                : "No favorites yet";
        }
    }

    public string SelectedServerSummary => SelectedServer is null
        ? "Select a server to stage direct connect."
        : $"{SelectedServer.Name} at {SelectedServer.Address}:{SelectedServer.GamePort}";

    public string ServerBrowserSubtitle => _state.Servers.Count > 0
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

    public void LoadInitialServers()
    {
        _state.Servers.Clear();
        foreach (var saved in _state.Settings.FavoriteServers)
        {
            if (string.IsNullOrWhiteSpace(saved.Address)) continue;
            _state.Servers.Add(new ServerItem
            {
                Name = string.IsNullOrWhiteSpace(saved.Name) ? saved.Address : saved.Name,
                Address = saved.Address,
                GamePort = saved.GamePort <= 0 ? 2302 : saved.GamePort,
                QueryPort = saved.QueryPort <= 0 ? 27016 : saved.QueryPort,
                IsFavorite = true,
                Status = "Favorite"
            });
        }

        LoadCachedPublicServers();
        RefreshVisibleServers();
        RaiseServerSummaryChanged();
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
            _state.SetStatus(_state.Servers.Count > 0
                ? $"Using cached server list. Public refresh failed: {ex.Message}"
                : $"Public server list failed: {ex.Message}");
        }
    }

    public async Task QueryServerAsync()
    {
        var address = string.IsNullOrWhiteSpace(_state.QueryAddress)
            ? _state.ServerAddress.Trim()
            : _state.QueryAddress.Trim();
        var gamePort = ParsePort(_state.QueryGamePortText, 2302);
        var queryPort = ParsePort(_state.QueryPortText, 27016);

        if (string.IsNullOrWhiteSpace(address))
            throw new InvalidOperationException("Enter a server address first.");

        _state.SetStatus($"Querying {address}:{queryPort}...");

        try
        {
            var server = await _serverQuery.QueryA2sAsync(address, gamePort, queryPort);
            UpsertServer(server);
            _state.QueryAddress = server.Address;
            _state.QueryGamePortText = server.GamePort.ToString();
            _state.QueryPortText = server.QueryPort.ToString();
            _state.SetStatus($"Server online: {server.Name}");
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

    public void AddFavorite()
    {
        var selected = SelectedServer;
        if (selected is null)
        {
            var address = _state.QueryAddress.Trim();
            if (string.IsNullOrWhiteSpace(address))
                throw new InvalidOperationException("Query or enter a server before adding it.");

            selected = new ServerItem
            {
                Name = address, Address = address,
                GamePort = ParsePort(_state.QueryGamePortText, 2302),
                QueryPort = ParsePort(_state.QueryPortText, 27016),
                Status = "Favorite"
            };
            UpsertServer(selected);
        }

        selected.IsFavorite = true;
        selected.Status = "Favorite";
        RefreshVisibleServers();
        RaiseServerSummaryChanged();
        PersistFavorites();
        _state.SetStatus("Favorite saved.");
    }

    public void RemoveSelectedServer()
    {
        if (SelectedServer is null) return;
        _state.Servers.Remove(SelectedServer);
        RefreshVisibleServers();
        SelectedServer = VisibleServers.FirstOrDefault() ?? _state.Servers.FirstOrDefault();
        RaiseServerSummaryChanged();
        PersistFavorites();
        _state.SetStatus("Server removed.");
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

    public void UseSelectedServerForConnect()
    {
        if (SelectedServer is null) throw new InvalidOperationException("Select a server first.");
        _state.ServerAddress = SelectedServer.Address;
        _state.ServerPortText = SelectedServer.GamePort.ToString();
        _state.QueryAddress = SelectedServer.Address;
        _state.QueryGamePortText = SelectedServer.GamePort.ToString();
        _state.QueryPortText = SelectedServer.QueryPort.ToString();
        _state.SetStatus($"Direct connect target set to {SelectedServer.Address}:{SelectedServer.GamePort}.");
    }

    public void SaveServerCache() => _serverCacheRepo.Save(_state.Servers);

    private async Task LoadPublicServersAsync(bool automatic)
    {
        if (IsLoadingPublicServers)
        {
            _state.SetStatus("Public server list is already refreshing...");
            return;
        }

        IsLoadingPublicServers = true;
        try
        {
            _state.SetStatus(automatic && _state.Servers.Count > 0
                ? $"Showing {_state.Servers.Count} cached/favorite servers. Refreshing public list..."
                : "Loading public DayZ servers...");

            Exception? dzsaError = null;
            try
            {
                var indexedServers = await _serverQuery.QueryDzsaPublicServersAsync();
                UpsertServers(indexedServers);
                SaveServerCache();
                _state.SetStatus($"Loaded {indexedServers.Count:N0} public servers from DZSA Launcher index. {_state.Servers.Count:N0} total listed.");
                return;
            }
            catch (Exception ex)
            {
                dzsaError = ex;
                _state.SetStatus("DZSA server index unavailable. Trying Steam master server fallback...");
            }

            var endpoints = await _serverQuery.QuerySteamMasterAsync(PublicServerFallbackMasterLimit);
            var selectedEndpoints = endpoints.Take(PublicServerFallbackDetailLimit).ToList();
            var discovered = AddDiscoveredPlaceholders(endpoints);

            _state.SetStatus($"Discovered {endpoints.Count:N0} public servers. Querying details for {selectedEndpoints.Count:N0}...");

            var semaphore = new SemaphoreSlim(PublicServerParallelQueries);
            var tasks = selectedEndpoints.Select(async ep =>
            {
                await semaphore.WaitAsync();
                try { return await _serverQuery.QueryA2sAsync(ep.Address.ToString(), 0, ep.Port); }
                catch { return null; }
                finally { semaphore.Release(); }
            });

            var detailedServers = (await Task.WhenAll(tasks))
                .Where(s => s is not null).Cast<ServerItem>().ToList();
            UpsertServers(detailedServers);

            SaveServerCache();
            _state.SetStatus(detailedServers.Count > 0
                ? $"Loaded {detailedServers.Count:N0} detailed public servers from Steam. {_state.Servers.Count:N0} total listed."
                : $"Discovered {discovered:N0} public servers. DZSA failed: {dzsaError!.Message}");
        }
        finally
        {
            IsLoadingPublicServers = false;
        }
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
                if (_state.Servers.Any(s =>
                    s.Address.Equals(cached.Address, StringComparison.OrdinalIgnoreCase)
                    && s.QueryPort == cached.QueryPort))
                    continue;

                _state.Servers.Add(new ServerItem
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

            if (SelectedServer is null) SelectedServer = _state.Servers.FirstOrDefault();
        }
        catch { }
    }

    private void PersistFavorites()
    {
        _state.Settings.FavoriteServers = _state.Servers
            .Where(s => s.IsFavorite)
            .Select(s => new SavedServer { Name = s.Name, Address = s.Address, GamePort = s.GamePort, QueryPort = s.QueryPort })
            .ToList();
        _settingsRepo.Save(_state.Settings);
    }

    private int AddDiscoveredPlaceholders(IEnumerable<IPEndPoint> endpoints)
    {
        var added = 0;
        foreach (var ep in endpoints)
        {
            var address = ep.Address.ToString();
            if (_state.Servers.Any(s =>
                s.Address.Equals(address, StringComparison.OrdinalIgnoreCase)
                && s.QueryPort == ep.Port))
                continue;

            _state.Servers.Add(new ServerItem
            {
                Name = address, Address = address,
                GamePort = ep.Port, QueryPort = ep.Port,
                Status = "Discovered", LastSeen = DateTime.Now
            });
            added++;
        }

        if (SelectedServer is null) SelectedServer = _state.Servers.FirstOrDefault();
        RefreshVisibleServers();
        RaiseServerSummaryChanged();
        return added;
    }

    private void RefreshVisibleServers()
    {
        _filteredServers = FilterServers().ToList();
        _visibleServerTotalCount = _filteredServers.Count;

        VisibleServers.Clear();
        foreach (var server in _filteredServers.Take(ServerPageSize))
            VisibleServers.Add(server);

        RaisePaginationChanged();
        RaiseEmptyStateChanged();
    }

    private void SetServerFilter(ref bool field, bool value)
    {
        if (!SetField(ref field, value)) return;
        RefreshVisibleServers();
    }

    private IEnumerable<ServerItem> FilterServers()
    {
        var terms = ServerSearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return _state.Servers.Where(s =>
            MatchesQuickFilters(s)
            && (terms.Length == 0 || terms.All(t => MatchesSearch(s, t))));
    }

    private bool MatchesQuickFilters(ServerItem server)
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

    private bool HasActiveRefinement() =>
        !string.IsNullOrWhiteSpace(ServerSearchText)
        || FilterThirdPersonServers || FilterFirstPersonServers
        || FilterPvpServers || FilterPveServers || !ShowEmptyServers;

    private static bool MatchesSearch(ServerItem server, string term) =>
        server.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Address.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.EndpointText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.QueryEndpointText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Map.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Version.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.Status.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.PerspectiveText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || server.PlayStyleText.Contains(term, StringComparison.OrdinalIgnoreCase);

    private void UpsertServer(ServerItem server, bool selectServer = true)
    {
        var existing = _state.Servers.FirstOrDefault(s =>
            s.Address.Equals(server.Address, StringComparison.OrdinalIgnoreCase)
            && s.QueryPort == server.QueryPort);

        if (existing is null)
        {
            _state.Servers.Add(server);
            if (selectServer || SelectedServer is null) SelectedServer = server;
            RefreshVisibleServers();
            RaiseServerSummaryChanged();
            return;
        }

        MergeServerDetails(existing, server);
        if (selectServer) SelectedServer = existing;
        RefreshVisibleServers();
        RaiseServerSummaryChanged();
    }

    private void UpsertServers(IEnumerable<ServerItem> servers)
    {
        var existingByKey = _state.Servers
            .Where(s => !string.IsNullOrWhiteSpace(s.Address))
            .GroupBy(s => ServerKey(s.Address, s.QueryPort), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var server in servers)
        {
            var key = ServerKey(server.Address, server.QueryPort);
            if (existingByKey.TryGetValue(key, out var existing))
            {
                MergeServerDetails(existing, server);
                continue;
            }
            _state.Servers.Add(server);
            existingByKey[key] = server;
            if (SelectedServer is null) SelectedServer = server;
        }

        RefreshVisibleServers();
        RaiseServerSummaryChanged();
    }

    private static void MergeServerDetails(ServerItem existing, ServerItem incoming)
    {
        var keepFavorite = existing.IsFavorite || incoming.IsFavorite;
        existing.Name = incoming.Name;
        existing.Address = incoming.Address;
        existing.GamePort = incoming.GamePort;
        existing.QueryPort = incoming.QueryPort;
        existing.Map = incoming.Map;
        existing.Players = incoming.Players;
        existing.MaxPlayers = incoming.MaxPlayers;
        existing.PingMs = incoming.PingMs;
        existing.RequiresPassword = incoming.RequiresPassword;
        existing.FirstPersonOnly = incoming.FirstPersonOnly;
        existing.IsPvp = incoming.IsPvp;
        existing.IsPve = incoming.IsPve;
        existing.Version = incoming.Version;
        existing.Status = incoming.Status;
        existing.LastSeen = incoming.LastSeen;
        existing.IsFavorite = keepFavorite;
    }

    private static string ServerKey(string address, int queryPort) => $"{address.Trim()}:{queryPort}";

    private void RaisePaginationChanged()
    {
        OnPropertyChanged(nameof(VisibleServerSummary));
        OnPropertyChanged(nameof(HasMoreServers));
    }

    private void RaiseEmptyStateChanged()
    {
        OnPropertyChanged(nameof(ServerRefreshStateText));
        OnPropertyChanged(nameof(ServerEmptyStateVisibility));
        OnPropertyChanged(nameof(ServerEmptyProgressVisibility));
        OnPropertyChanged(nameof(ServerEmptyStateTitle));
        OnPropertyChanged(nameof(ServerEmptyStateDescription));
    }

    private void RaiseServerDetailChanged()
    {
        OnPropertyChanged(nameof(SelectedServerSummary));
        OnPropertyChanged(nameof(SelectedServerName));
        OnPropertyChanged(nameof(SelectedServerEndpoint));
        OnPropertyChanged(nameof(SelectedServerMap));
        OnPropertyChanged(nameof(SelectedServerPopulation));
        OnPropertyChanged(nameof(SelectedServerPing));
        OnPropertyChanged(nameof(SelectedServerAccess));
        OnPropertyChanged(nameof(SelectedServerLastSeen));
        OnPropertyChanged(nameof(SelectedServerFavoriteState));
    }

    private void RaiseServerSummaryChanged()
    {
        OnPropertyChanged(nameof(ServerCountSummary));
        OnPropertyChanged(nameof(FavoriteServerSummary));
        OnPropertyChanged(nameof(ServerBrowserSubtitle));
        RaiseServerDetailChanged();
        RaisePaginationChanged();
        RaiseEmptyStateChanged();
    }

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
