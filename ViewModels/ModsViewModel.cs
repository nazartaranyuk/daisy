using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class ModsViewModel : INotifyPropertyChanged
{
    private readonly AppState _state;
    private readonly IModDiscoveryService _modDiscovery;
    private string _modSearchText = string.Empty;

    public ObservableCollection<ModItem> VisibleMods { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public ModsViewModel(AppState state, IModDiscoveryService modDiscovery)
    {
        _state = state;
        _modDiscovery = modDiscovery;
    }

    public string ModSearchText
    {
        get => _modSearchText;
        set { if (SetField(ref _modSearchText, value)) FilterVisibleMods(); }
    }

    public int SelectedModCount => _state.AllMods.Count(m => m.IsSelected);

    public string ModInventorySummary => _state.AllMods.Count > 0
        ? $"{SelectedModCount} selected / {_state.AllMods.Count} installed"
        : "No installed mods found";

    public string VisibleModSummary => VisibleMods.Count > 0
        ? $"{VisibleMods.Count} visible" : "No visible mods";

    public void RefreshMods()
    {
        foreach (var mod in _state.AllMods) mod.PropertyChanged -= Mod_PropertyChanged;
        _state.AllMods.Clear();

        var gameRoot = _state.GameRoot.Trim();
        if (string.IsNullOrWhiteSpace(gameRoot) || !Directory.Exists(gameRoot))
        {
            VisibleMods.Clear();
            RaiseModSummaryChanged();
            _state.SetStatus("Set a valid DayZ folder before scanning mods.");
            return;
        }

        var selected = new HashSet<string>(_state.Settings.SelectedModPaths, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var mod in _modDiscovery.DiscoverMods(gameRoot))
        {
            if (!seen.Add(mod.Path)) continue;
            mod.IsSelected = selected.Contains(mod.Path);
            mod.PropertyChanged += Mod_PropertyChanged;
            _state.AllMods.Add(mod);
        }

        FilterVisibleMods();
        RaiseModSummaryChanged();
        _state.SetStatus($"Found {_state.AllMods.Count} local mods.");
    }

    public void SelectAllMods()
    {
        foreach (var mod in _state.AllMods) mod.IsSelected = true;
        RaiseModSummaryChanged();
    }

    public void ClearMods()
    {
        foreach (var mod in _state.AllMods) mod.IsSelected = false;
        RaiseModSummaryChanged();
    }

    private void FilterVisibleMods()
    {
        VisibleMods.Clear();
        var query = ModSearchText.Trim();
        foreach (var mod in _state.AllMods.Where(m =>
            string.IsNullOrWhiteSpace(query)
            || m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || m.Source.Contains(query, StringComparison.OrdinalIgnoreCase)
            || m.Path.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            VisibleMods.Add(mod);
        }
        OnPropertyChanged(nameof(VisibleModSummary));
    }

    private void Mod_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModItem.IsSelected))
            RaiseModSummaryChanged();
    }

    private void RaiseModSummaryChanged()
    {
        OnPropertyChanged(nameof(SelectedModCount));
        OnPropertyChanged(nameof(ModInventorySummary));
        OnPropertyChanged(nameof(VisibleModSummary));
    }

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
