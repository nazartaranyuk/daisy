using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class ServerItem : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _map = string.Empty;
    private int _players;
    private int _maxPlayers;
    private int _pingMs;
    private bool _requiresPassword;
    private bool _firstPersonOnly;
    private bool _isPvp;
    private bool _isPve;
    private bool _isFavorite;
    private string _status = string.Empty;
    private DateTime _lastSeen;
    private string _version = string.Empty;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string Address { get; set; } = string.Empty;
    public int GamePort { get; set; } = 2302;
    public int QueryPort { get; set; } = 27016;

    public string Map
    {
        get => _map;
        set => SetField(ref _map, value);
    }

    public int Players
    {
        get => _players;
        set
        {
            if (SetField(ref _players, value))
            {
                OnPropertyChanged(nameof(PlayerText));
                OnPropertyChanged(nameof(AvailabilityText));
            }
        }
    }

    public int MaxPlayers
    {
        get => _maxPlayers;
        set
        {
            if (SetField(ref _maxPlayers, value))
            {
                OnPropertyChanged(nameof(PlayerText));
                OnPropertyChanged(nameof(AvailabilityText));
            }
        }
    }

    public int PingMs
    {
        get => _pingMs;
        set
        {
            if (SetField(ref _pingMs, value))
                OnPropertyChanged(nameof(PingText));
        }
    }

    public bool RequiresPassword
    {
        get => _requiresPassword;
        set
        {
            if (SetField(ref _requiresPassword, value))
            {
                OnPropertyChanged(nameof(PasswordText));
                OnPropertyChanged(nameof(AvailabilityText));
            }
        }
    }

    public bool FirstPersonOnly
    {
        get => _firstPersonOnly;
        set
        {
            if (SetField(ref _firstPersonOnly, value))
                OnPropertyChanged(nameof(PerspectiveText));
        }
    }

    public bool IsPvp
    {
        get => _isPvp;
        set
        {
            if (SetField(ref _isPvp, value))
                OnPropertyChanged(nameof(PlayStyleText));
        }
    }

    public bool IsPve
    {
        get => _isPve;
        set
        {
            if (SetField(ref _isPve, value))
                OnPropertyChanged(nameof(PlayStyleText));
        }
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (SetField(ref _isFavorite, value))
            {
                OnPropertyChanged(nameof(FavoriteGlyph));
                OnPropertyChanged(nameof(FavoriteText));
            }
        }
    }

    public string Status
    {
        get => _status;
        set
        {
            if (SetField(ref _status, value))
                OnPropertyChanged(nameof(AvailabilityText));
        }
    }

    public DateTime LastSeen
    {
        get => _lastSeen;
        set
        {
            if (SetField(ref _lastSeen, value))
                OnPropertyChanged(nameof(LastSeenText));
        }
    }

    public string Version
    {
        get => _version;
        set
        {
            if (SetField(ref _version, value))
                OnPropertyChanged(nameof(VersionText));
        }
    }

    public List<ServerMod> Mods { get; set; } = new();

    public string PlayerText => MaxPlayers > 0 ? $"{Players}/{MaxPlayers}" : "-";
    public string PingText => PingMs > 0 ? $"{PingMs} ms" : "-";
    public string PasswordText => RequiresPassword ? "Yes" : "No";
    public string PerspectiveText => FirstPersonOnly ? "1PP" : "3PP";

    public string PlayStyleText
    {
        get
        {
            if (IsPvp && IsPve) return "PvPvE";
            if (IsPvp) return "PvP";
            if (IsPve) return "PvE";
            return "Mode unknown";
        }
    }

    public string AvailabilityText
    {
        get
        {
            if (MaxPlayers > 0 && Players >= MaxPlayers) return "Full";
            if (RequiresPassword) return "Locked";
            return string.IsNullOrWhiteSpace(Status) ? "Open" : Status;
        }
    }

    public string FavoriteGlyph => IsFavorite ? "★" : "☆";
    public string FavoriteText => IsFavorite ? "Favorite" : "Not favorite";
    public string EndpointText => $"{Address}:{GamePort}";
    public string QueryEndpointText => $"{Address}:{QueryPort}";
    public string LastSeenText => LastSeen == default ? "Not queried" : LastSeen.ToString("g");
    public string VersionText => string.IsNullOrWhiteSpace(Version) ? "Version unknown" : Version;

    public event PropertyChangedEventHandler? PropertyChanged;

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
