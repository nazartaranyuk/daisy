using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly AppState _state;
    private readonly ISettingsRepository _settingsRepo;

    public event PropertyChangedEventHandler? PropertyChanged;

    public SettingsViewModel(AppState state, ISettingsRepository settingsRepo)
    {
        _state = state;
        _settingsRepo = settingsRepo;
        _state.PropertyChanged += OnStateChanged;
    }

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AppState.GameRoot):
                OnPropertyChanged(nameof(GameRoot));
                RaisePathPropertiesChanged();
                break;
            case nameof(AppState.SteamExe):
                OnPropertyChanged(nameof(SteamExe));
                RaisePathPropertiesChanged();
                break;
            case nameof(AppState.Nickname):
                OnPropertyChanged(nameof(Nickname));
                break;
            case nameof(AppState.ExtraArgs):
                OnPropertyChanged(nameof(ExtraArgs));
                break;
            case nameof(AppState.UseNoLauncher):
                OnPropertyChanged(nameof(UseNoLauncher));
                break;
            case nameof(AppState.UseBattleEye):
                OnPropertyChanged(nameof(UseBattleEye));
                break;
        }
    }

    public string GameRoot
    {
        get => _state.GameRoot;
        set => _state.GameRoot = value;
    }

    public string SteamExe
    {
        get => _state.SteamExe;
        set => _state.SteamExe = value;
    }

    public string Nickname
    {
        get => _state.Nickname;
        set => _state.Nickname = value;
    }

    public string ExtraArgs
    {
        get => _state.ExtraArgs;
        set => _state.ExtraArgs = value;
    }

    public bool UseNoLauncher
    {
        get => _state.UseNoLauncher;
        set => _state.UseNoLauncher = value;
    }

    public bool UseBattleEye
    {
        get => _state.UseBattleEye;
        set => _state.UseBattleEye = value;
    }

    public bool HasValidGameRoot => !string.IsNullOrWhiteSpace(_state.GameRoot) && Directory.Exists(_state.GameRoot);
    public bool HasValidSteamExe => !string.IsNullOrWhiteSpace(_state.SteamExe) && File.Exists(_state.SteamExe);
    public bool CanLaunch => HasValidGameRoot;

    public string GamePathStatus => HasValidGameRoot ? "Game folder ready" : "Game folder required";
    public string SteamPathStatus => HasValidSteamExe ? "Steam detected" : "Steam path optional";
    public string GamePathDisplay => HasValidGameRoot ? _state.GameRoot : "Set the DayZ folder in Settings.";
    public string SteamPathDisplay => HasValidSteamExe ? _state.SteamExe : "Steam is optional when direct launch is available.";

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

    private void RaisePathPropertiesChanged()
    {
        OnPropertyChanged(nameof(HasValidGameRoot));
        OnPropertyChanged(nameof(HasValidSteamExe));
        OnPropertyChanged(nameof(CanLaunch));
        OnPropertyChanged(nameof(GamePathStatus));
        OnPropertyChanged(nameof(SteamPathStatus));
        OnPropertyChanged(nameof(GamePathDisplay));
        OnPropertyChanged(nameof(SteamPathDisplay));
        OnPropertyChanged(nameof(PathReadinessSummary));
        OnPropertyChanged(nameof(WorkshopAccessSummary));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
