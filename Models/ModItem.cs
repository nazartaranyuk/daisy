using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Daisy;

public sealed class ModItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public string Name { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedText));
        }
    }

    public string SourceBadge => string.IsNullOrWhiteSpace(Source) ? "Unknown" : Source;
    public string SelectedText => IsSelected ? "Selected" : "Available";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
