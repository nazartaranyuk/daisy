using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly AppState _state;
    private readonly ISettingsRepository _settingsRepo;
    private readonly ILocalizationService _loc;
    private readonly IThemeService _theme;

    public event PropertyChangedEventHandler? PropertyChanged;

    public SettingsViewModel(AppState state, ISettingsRepository settingsRepo, ILocalizationService loc, IThemeService theme)
    {
        _state = state;
        _settingsRepo = settingsRepo;
        _loc = loc;
        _theme = theme;
        _state.PropertyChanged += OnStateChanged;
        _loc.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SelectedLanguage));
            RaisePathPropertiesChanged();
        };
        _theme.PaletteChanged += (_, _) => OnPropertyChanged(nameof(SelectedPalette));
    }

    // Colour palette — recolours buttons/accents and the background glow live.
    public IReadOnlyList<Palette> Palettes => _theme.Palettes;

    public Palette? SelectedPalette
    {
        get => _theme.Palettes.FirstOrDefault(p => p.Key == _theme.PaletteKey);
        set
        {
            if (value is null || value.Key == _theme.PaletteKey) return;
            _state.Palette = value.Key;
            _theme.SetPalette(value.Key);
            PersistPreferences();
            OnPropertyChanged(nameof(SelectedPalette));
        }
    }

    // Languages are discovered from the Strings folder; the picker is fully data-driven.
    public IReadOnlyList<LanguageOption> AvailableLanguages => _loc.AvailableLanguages;

    public LanguageOption? SelectedLanguage
    {
        get => _loc.AvailableLanguages.FirstOrDefault(l => l.Code == _loc.Language);
        set
        {
            if (value is null || value.Code == _loc.Language) return;
            _state.Language = value.Code;
            _loc.SetLanguage(value.Code);
            PersistPreferences();
            OnPropertyChanged(nameof(SelectedLanguage));
        }
    }

    // Language and palette are preferences — persist them immediately so they survive a
    // restart without requiring the user to press "Save profile".
    private void PersistPreferences()
    {
        _state.Settings.Language = _state.Language;
        _state.Settings.Palette = _state.Palette;
        _settingsRepo.Save(_state.Settings);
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

    public string GamePathStatus => _loc.Get(HasValidGameRoot ? "GameFolderReady" : "GameFolderRequired");
    public string SteamPathStatus => _loc.Get(HasValidSteamExe ? "SteamDetected" : "SteamOptional");
    public string GamePathDisplay => HasValidGameRoot ? _state.GameRoot : "Set the DayZ folder in Settings.";
    public string SteamPathDisplay => HasValidSteamExe ? _state.SteamExe : "Steam is optional when direct launch is available.";

    public string PathReadinessSummary
    {
        get
        {
            if (HasValidGameRoot && HasValidSteamExe) return _loc.Get("PathsAllReady");
            if (HasValidGameRoot) return _loc.Get("PathsGameReady");
            return _loc.Get("PathsSetGame");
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
