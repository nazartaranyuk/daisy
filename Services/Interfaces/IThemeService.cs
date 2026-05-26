using System.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Daisy;

/// <summary>A selectable colour palette: the accent (buttons, toggles, nav) and the
/// background glow colours.</summary>
public sealed class Palette
{
    public string Key { get; init; } = "";
    public string Name { get; init; } = "";
    public Color Accent { get; init; }
    public Color AccentHover { get; init; }
    public Color AccentPressed { get; init; }
    public Color OnAccent { get; init; }   // text/glyph colour on top of the accent
    public Color Glow { get; init; }        // primary background bloom
    public Color Ember { get; init; }       // secondary background bloom

    /// <summary>Swatch brush for the picker (built on the UI thread).</summary>
    public SolidColorBrush AccentBrush { get; init; } = new();

    public override string ToString() => Name;
}

public interface IThemeService : INotifyPropertyChanged
{
    IReadOnlyList<Palette> Palettes { get; }
    string PaletteKey { get; }
    void SetPalette(string key);
    event EventHandler? PaletteChanged;
}
