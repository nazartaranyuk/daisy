using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class AppState : INotifyPropertyChanged
{
    private string _language = "en";
    private string _palette = "amber";
    private string _gameRoot = string.Empty;
    private string _steamExe = string.Empty;
    private string _nickname = string.Empty;
    private string _extraArgs = string.Empty;
    private bool _useNoLauncher = true;
    private string _password = string.Empty;
    private string _serverAddress = string.Empty;
    private string _serverPortText = "2302";
    private string _queryAddress = string.Empty;
    private string _queryGamePortText = "2302";
    private string _queryPortText = "27016";
    private string _statusMessage = "Ready";
    private InfoBarSeverity _statusSeverity = InfoBarSeverity.Informational;
    private LauncherSettings _settings = new();

    public string Language        { get => _language;        set => SetField(ref _language, value); }
    public string Palette         { get => _palette;         set => SetField(ref _palette, value); }
    public string GameRoot        { get => _gameRoot;        set => SetField(ref _gameRoot, value); }
    public string SteamExe        { get => _steamExe;        set => SetField(ref _steamExe, value); }
    public string Nickname        { get => _nickname;        set => SetField(ref _nickname, value); }
    public string ExtraArgs       { get => _extraArgs;       set => SetField(ref _extraArgs, value); }
    public bool   UseNoLauncher   { get => _useNoLauncher;   set => SetField(ref _useNoLauncher, value); }
    private bool _useBattleEye = true;
    public bool   UseBattleEye    { get => _useBattleEye;    set => SetField(ref _useBattleEye, value); }
    public string Password        { get => _password;        set => SetField(ref _password, value); }
    public string ServerAddress   { get => _serverAddress;   set => SetField(ref _serverAddress, value); }
    public string ServerPortText  { get => _serverPortText;  set => SetField(ref _serverPortText, value); }
    public string QueryAddress    { get => _queryAddress;    set => SetField(ref _queryAddress, value); }
    public string QueryGamePortText { get => _queryGamePortText; set => SetField(ref _queryGamePortText, value); }
    public string QueryPortText   { get => _queryPortText;   set => SetField(ref _queryPortText, value); }
    public string StatusMessage   { get => _statusMessage;   set => SetField(ref _statusMessage, value); }
    public InfoBarSeverity StatusSeverity { get => _statusSeverity; set => SetField(ref _statusSeverity, value); }
    public LauncherSettings Settings { get => _settings;     set => SetField(ref _settings, value); }

    public ObservableCollection<ServerItem> Servers { get; } = new();
    public ObservableCollection<ModItem> AllMods { get; } = new();

    public void SetStatus(string message, InfoBarSeverity severity = InfoBarSeverity.Informational)
    {
        StatusMessage = message;
        StatusSeverity = severity;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
