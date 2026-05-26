using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using System.ComponentModel;
using Windows.UI;

namespace Daisy;

/// <summary>
/// Applies a colour palette at runtime: recolours the accent brushes declared in App.xaml
/// (buttons, toggles, nav selection) and rebuilds the <see cref="FrostedGlassBrush"/> glow.
/// </summary>
public sealed class ThemeService : IThemeService
{
    public const string DefaultPalette = "amber";

    private readonly List<Palette> _palettes;
    private string _key = DefaultPalette;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? PaletteChanged;

    public ThemeService()
    {
        _palettes = BuildPalettes();
    }

    public IReadOnlyList<Palette> Palettes => _palettes;
    public string PaletteKey => _key;

    public void SetPalette(string key)
    {
        var palette = _palettes.FirstOrDefault(p => p.Key == key) ?? _palettes[0];
        _key = palette.Key;
        ApplyAccent(palette);
        ApplyGlow(palette);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PaletteKey)));
        PaletteChanged?.Invoke(this, EventArgs.Empty);
    }

    // Recolour every accent brush key defined in App.xaml. Changing a shared SolidColorBrush's
    // Color updates all controls bound to it instantly.
    private static void ApplyAccent(Palette p)
    {
        var res = Application.Current.Resources;
        void B(string key, Color c)
        {
            if (res.TryGetValue(key, out var o) && o is SolidColorBrush brush) brush.Color = c;
        }

        B("AccentFillColorDefaultBrush", p.Accent);
        B("AccentFillColorSecondaryBrush", p.AccentHover);
        B("AccentFillColorTertiaryBrush", p.AccentPressed);
        B("SystemAccentColorLight2", p.AccentHover);

        B("AccentButtonBackground", p.Accent);
        B("AccentButtonBackgroundPointerOver", p.AccentHover);
        B("AccentButtonBackgroundPressed", p.AccentPressed);
        B("AccentButtonForeground", p.OnAccent);
        B("AccentButtonForegroundPointerOver", p.OnAccent);
        B("AccentButtonForegroundPressed", p.OnAccent);
        B("TextOnAccentFillColorPrimaryBrush", p.OnAccent);

        B("ToggleButtonBackgroundChecked", p.Accent);
        B("ToggleButtonBackgroundCheckedPointerOver", p.AccentHover);
        B("ToggleButtonBackgroundCheckedPressed", p.AccentPressed);
        B("ToggleButtonForegroundChecked", p.OnAccent);
        B("ToggleButtonForegroundCheckedPointerOver", p.OnAccent);
        B("ToggleButtonForegroundCheckedPressed", p.OnAccent);

        B("NavigationViewSelectionIndicatorForeground", p.Accent);
        B("NavigationViewItemBackgroundSelected", WithAlpha(p.Accent, 0x26));
        B("NavigationViewItemBackgroundSelectedPointerOver", WithAlpha(p.Accent, 0x33));
        B("NavigationViewItemBackgroundSelectedPressed", WithAlpha(p.Accent, 0x1F));
        B("NavigationViewItemForegroundSelected", Lighten(p.Accent, 0.78));
        B("NavigationViewItemForegroundSelectedPointerOver", Lighten(p.Accent, 0.88));
        B("NavigationViewItemForegroundSelectedPressed", Lighten(p.Accent, 0.78));
    }

    private static void ApplyGlow(Palette p)
    {
        if (Application.Current.Resources.TryGetValue("AppBackgroundBrush", out var o) && o is FrostedGlassBrush fg)
            fg.SetGlow(p.Glow, p.Ember);
    }

    private static List<Palette> BuildPalettes() => new()
    {
        Make("amber",   "Amber",   0xFF,0xB2,0x3F, 0xFF,0xC0,0x61, 0xD9,0x95,0x2E, dark:true,  240,150,50, 200, 90,25),
        Make("azure",   "Azure",   0x3B,0x9E,0xFF, 0x5D,0xB0,0xFF, 0x2C,0x82,0xE0, dark:false,  60,140,240, 30, 80,200),
        Make("emerald", "Emerald", 0x2F,0xBF,0x71, 0x46,0xD3,0x89, 0x25,0xA0,0x5E, dark:true,   45,200,120, 25,150, 85),
        Make("crimson", "Crimson", 0xFF,0x4D,0x5E, 0xFF,0x6B,0x79, 0xE0,0x3B,0x4B, dark:false, 235, 70, 90, 170,35, 55),
        Make("violet",  "Violet",  0xA0,0x7B,0xFF, 0xB5,0x96,0xFF, 0x87,0x5F,0xE6, dark:false, 150,110,245, 105,65,205),
    };

    private static Palette Make(
        string key, string name,
        byte ar, byte ag, byte ab,
        byte hr, byte hg, byte hb,
        byte pr, byte pg, byte pb,
        bool dark,
        byte glr, byte glg, byte glb,
        byte emr, byte emg, byte emb)
    {
        var accent = Color.FromArgb(0xFF, ar, ag, ab);
        return new Palette
        {
            Key = key,
            Name = name,
            Accent = accent,
            AccentHover = Color.FromArgb(0xFF, hr, hg, hb),
            AccentPressed = Color.FromArgb(0xFF, pr, pg, pb),
            OnAccent = dark ? Color.FromArgb(0xFF, 0x16, 0x12, 0x0A) : Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF),
            Glow = Color.FromArgb(0xFF, glr, glg, glb),
            Ember = Color.FromArgb(0xFF, emr, emg, emb),
            AccentBrush = new SolidColorBrush(accent),
        };
    }

    private static Color WithAlpha(Color c, byte a) => Color.FromArgb(a, c.R, c.G, c.B);

    private static Color Lighten(Color c, double t) => Color.FromArgb(
        0xFF,
        (byte)(c.R + (255 - c.R) * t),
        (byte)(c.G + (255 - c.G) * t),
        (byte)(c.B + (255 - c.B) * t));
}
