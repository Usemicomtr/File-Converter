using System.Globalization;
using System.Text.Json;
using Usemi.FileConverter.Core.Interfaces;

namespace Usemi.FileConverter.Infrastructure.Localization;

public sealed class JsonLocalizationService : ILocalizationService
{
    private readonly string _languagesDirectory;
    private readonly Dictionary<string, Dictionary<string, string>> _translations = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<(string Code, string DisplayName)> AvailableLanguages { get; } =
    [
        ("en-US", "English (US)"),
        ("tr-TR", "Türkçe (TR)"),
        ("de-DE", "Deutsch (DE)"),
        ("fr-FR", "Français (FR)")
    ];

    public string CurrentLanguage { get; private set; } = "en-US";
    public event EventHandler? LanguageChanged;

    public JsonLocalizationService(string? languagesDirectory = null)
    {
        _languagesDirectory = ResolveLanguagesDirectory(languagesDirectory);
        LoadAll();
    }

    public string this[string key] => GetString(key);

    public string GetString(string key)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;

        if (_translations.TryGetValue(CurrentLanguage, out var active) && active.TryGetValue(key, out var value))
            return value;

        if (_translations.TryGetValue("en-US", out var fallback) && fallback.TryGetValue(key, out var fbValue))
            return fbValue;

        return key;
    }

    public string Format(string key, params object[] args)
    {
        var template = GetString(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch
        {
            return template;
        }
    }

    public void SetLanguage(string languageCode)
    {
        var resolved = ResolveLanguageCode(languageCode);
        if (string.Equals(CurrentLanguage, resolved, StringComparison.OrdinalIgnoreCase))
            return;

        CurrentLanguage = resolved;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplySystemLanguage()
    {
        var culture = CultureInfo.CurrentUICulture.Name;
        SetLanguage(culture);
    }

    public IReadOnlyList<string> GetMissingKeys(string languageCode)
    {
        if (!_translations.TryGetValue("en-US", out var reference))
            return [];

        if (!_translations.TryGetValue(languageCode, out var target))
            return reference.Keys.ToList();

        return reference.Keys.Where(k => !target.ContainsKey(k)).ToList();
    }

    private string ResolveLanguageCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return "en-US";

        if (_translations.ContainsKey(code))
            return AvailableLanguages.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase)).Code ?? code;

        var prefix = code.Split('-')[0];
        var match = AvailableLanguages.FirstOrDefault(l => l.Code.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrEmpty(match.Code) ? "en-US" : match.Code;
    }

    private void LoadAll()
    {
        if (!Directory.Exists(_languagesDirectory))
            return;

        foreach (var file in Directory.GetFiles(_languagesDirectory, "*.json"))
        {
            try
            {
                var code = Path.GetFileNameWithoutExtension(file);
                var json = File.ReadAllText(file);
                var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (dict is not null)
                    _translations[code] = new Dictionary<string, string>(dict, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                // Skip invalid translation files
            }
        }
    }

    private static string ResolveLanguagesDirectory(string? provided)
    {
        if (!string.IsNullOrWhiteSpace(provided) && Directory.Exists(provided))
            return provided;

        var besideApp = Path.Combine(AppContext.BaseDirectory, "languages");
        if (Directory.Exists(besideApp))
            return besideApp;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && dir is not null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "languages");
            if (Directory.Exists(candidate))
                return candidate;
        }

        return besideApp;
    }
}
