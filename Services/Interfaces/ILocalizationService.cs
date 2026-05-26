using System.ComponentModel;

namespace Daisy;

/// <summary>A selectable UI language (code + native display name).</summary>
public sealed class LanguageOption
{
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public override string ToString() => Name;
}

/// <summary>
/// Provides localized UI strings and supports switching language live (without a
/// restart). XAML binds to the indexer, e.g.
/// <c>{Binding [NavPlay], Source={StaticResource Loc}}</c>; view-models use
/// <see cref="Get"/> / <see cref="Format"/> for computed strings.
/// </summary>
public interface ILocalizationService : INotifyPropertyChanged
{
    /// <summary>Active language code (e.g. "en", "uk", "ro").</summary>
    string Language { get; }

    /// <summary>All languages discovered from the Strings folder, for the picker.</summary>
    IReadOnlyList<LanguageOption> AvailableLanguages { get; }

    /// <summary>Switches the active language and refreshes all bindings live.</summary>
    void SetLanguage(string language);

    /// <summary>Localized string for <paramref name="key"/> (falls back to English, then the key).</summary>
    string this[string key] { get; }

    /// <summary>Same as the indexer; convenient from C#.</summary>
    string Get(string key);

    /// <summary>Localized format string with arguments applied.</summary>
    string Format(string key, params object[] args);

    /// <summary>Raised after the language changes so view-models can refresh computed strings.</summary>
    event EventHandler? LanguageChanged;
}
