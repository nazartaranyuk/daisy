using System.ComponentModel;
using System.Text.Json;

namespace Daisy;

/// <summary>
/// Loads UI strings from <c>Strings/&lt;code&gt;.json</c> next to the executable. Adding a new
/// language is just dropping another JSON file there (it must contain a "LanguageName" key
/// plus the same string keys) — no code changes required.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    public const string DefaultLanguage = "en";
    private const string LanguageNameKey = "LanguageName";

    private readonly Dictionary<string, Dictionary<string, string>> _tables = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LanguageOption> _languages = new();
    private string _language = DefaultLanguage;

    public LocalizationService()
    {
        LoadFromDisk();
    }

    public string Language => _language;

    public IReadOnlyList<LanguageOption> AvailableLanguages => _languages;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    public void SetLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language) || !_tables.ContainsKey(language))
            language = _tables.ContainsKey(DefaultLanguage) ? DefaultLanguage
                     : _languages.FirstOrDefault()?.Code ?? DefaultLanguage;
        if (_language == language) return;

        _language = language;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        // Refresh every {Binding [Key]} in the UI.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public string this[string key] => Get(key);

    public string Get(string key)
    {
        if (_tables.TryGetValue(_language, out var table) && table.TryGetValue(key, out var value))
            return value;
        if (_tables.TryGetValue(DefaultLanguage, out var en) && en.TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    public string Format(string key, params object[] args) => string.Format(Get(key), args);

    private void LoadFromDisk()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Strings");
        if (!Directory.Exists(dir)) return;

        foreach (var file in Directory.EnumerateFiles(dir, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var table = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (table is null || table.Count == 0) continue;

                var code = Path.GetFileNameWithoutExtension(file);
                _tables[code] = table;
                var name = table.TryGetValue(LanguageNameKey, out var n) && !string.IsNullOrWhiteSpace(n) ? n : code;
                _languages.Add(new LanguageOption { Code = code, Name = name });
            }
            catch
            {
                // Skip a malformed language file rather than crashing the app.
            }
        }

        // English first, then alphabetical by display name — stable order for the picker.
        _languages.Sort((a, b) =>
            a.Code.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase) ? -1 :
            b.Code.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase) ? 1 :
            string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
    }
}
