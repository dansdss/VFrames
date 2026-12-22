// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace VFrames.Core;

/// <summary>A selectable UI language discovered from the program folder.</summary>
public sealed class LanguageOption
{
    public string Code { get; }
    public string NativeName { get; }

    public LanguageOption(string code, string nativeName)
    {
        Code = code;
        NativeName = nativeName;
    }

    public override string ToString() => NativeName;
}

/// <summary>
/// Localized message catalog. English is embedded in the assembly and is always the fallback.
/// Additional languages are JSON files named XX.json in the languages folder; legacy
/// lang-XX.json files next to the executable are also accepted.
/// </summary>
public sealed class Messages
{
    public const string DefaultLanguage = "en";
    private const string ResourceName = "lang-en.json";
    private const string LanguagesFolderName = "languages";
    private static readonly object EmbeddedLock = new();
    private static Dictionary<string, string>? _embedded;

    private readonly Dictionary<string, string> _values;

    public string LanguageCode { get; }

    private Messages(string languageCode, Dictionary<string, string> values)
    {
        LanguageCode = languageCode;
        _values = values;
    }

    /// <summary>Returns the text for a key, or the key itself if it is missing.</summary>
    public string Get(string key) => _values.TryGetValue(key, out var value) ? value : key;

    /// <summary>Returns the text for a key with {name} placeholders replaced.</summary>
    public string Format(string key, params (string Key, object? Value)[] args)
    {
        var text = Get(key);
        foreach (var (name, value) in args)
        {
            var replacement = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            text = text.Replace("{" + name + "}", replacement, StringComparison.Ordinal);
        }
        return text;
    }

    /// <summary>Returns the display name of a language in the current interface language.</summary>
    public string GetLanguageDisplayName(LanguageOption language)
    {
        var key = "language." + language.Code.ToLowerInvariant();
        var text = Get(key);
        if (!string.Equals(text, key, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(text))
            return text;

        // A catalog may not know about a newly added language yet; fall back to its native name.
        return string.IsNullOrWhiteSpace(language.NativeName) ? language.Code : language.NativeName;
    }

    /// <summary>
    /// Loads the requested language, or the system language when languageCode is null/empty.
    /// Missing translations fall back to English. Problems are reported through the optional warn callback.
    /// </summary>
    public static Messages Load(string? languageCode, string? appDirectory = null, Action<string>? warn = null)
    {
        var embedded = GetEmbedded();
        var directory = string.IsNullOrWhiteSpace(appDirectory) ? AppContext.BaseDirectory : appDirectory!;
        var english = new Messages(DefaultLanguage, embedded);

        var explicitRequest = !string.IsNullOrWhiteSpace(languageCode);
        var requested = explicitRequest ? languageCode!.Trim() : DetectSystemLanguage();
        if (string.IsNullOrWhiteSpace(requested) || requested.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            return english;

        var file = FindLanguageFile(directory, requested);
        if (file == null)
        {
            if (explicitRequest)
                warn?.Invoke(english.Format("error.language_not_found", ("lang", requested)));
            return english;
        }

        try
        {
            var external = ReadCatalog(File.ReadAllText(file, Encoding.UTF8));
            var merged = new Dictionary<string, string>(embedded, StringComparer.Ordinal);
            foreach (var pair in external)
            {
                if (!string.IsNullOrEmpty(pair.Value))
                    merged[pair.Key] = pair.Value;
            }
            return new Messages(ExtractCode(file), merged);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            warn?.Invoke(english.Format("error.invalid_language_file", ("file", Path.GetFileName(file)), ("message", ex.Message)));
            return english;
        }
    }

    /// <summary>
    /// Lists English plus every valid language file found in the languages folder
    /// (legacy lang-XX.json files next to the executable are also accepted).
    /// </summary>
    public static IReadOnlyList<LanguageOption> GetAvailableLanguages(string? appDirectory = null)
    {
        var embedded = GetEmbedded();
        var englishName = embedded.TryGetValue("language.name", out var name) ? name : "English";
        var languages = new List<LanguageOption> { new(DefaultLanguage, englishName) };
        var directory = string.IsNullOrWhiteSpace(appDirectory) ? AppContext.BaseDirectory : appDirectory!;

        try
        {
            if (!Directory.Exists(directory))
                return languages;

            foreach (var file in EnumerateLanguageFiles(directory))
            {
                var code = ExtractCode(file);
                if (string.IsNullOrEmpty(code) || code.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase))
                    continue;

                string nativeName = code;
                try
                {
                    using var document = JsonDocument.Parse(
                        File.ReadAllText(file, Encoding.UTF8),
                        new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                    if (document.RootElement.ValueKind == JsonValueKind.Object
                        && document.RootElement.TryGetProperty("language.name", out var nameElement)
                        && nameElement.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(nameElement.GetString()))
                    {
                        nativeName = nameElement.GetString()!;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
                {
                    continue;
                }

                if (!languages.Any(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    languages.Add(new LanguageOption(code, nativeName));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unreadable folder should not prevent English from working.
        }

        return languages;
    }

    private static Dictionary<string, string> GetEmbedded()
    {
        lock (EmbeddedLock)
        {
            if (_embedded != null)
                return _embedded;

            var assembly = typeof(Messages).Assembly;
            using var stream = assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            _embedded = ReadCatalog(reader.ReadToEnd());
            return _embedded;
        }
    }

    private static Dictionary<string, string> ReadCatalog(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new JsonException("The language file must contain a JSON object.");

        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
                result[property.Name] = property.Value.GetString() ?? string.Empty;
        }
        return result;
    }

    private static string ExtractCode(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        if (name.StartsWith("lang-", StringComparison.OrdinalIgnoreCase))
            name = name["lang-".Length..];
        return name.Trim();
    }

    private static IEnumerable<string> EnumerateLanguageFiles(string directory)
    {
        var languagesDirectory = Path.Combine(directory, LanguagesFolderName);
        if (Directory.Exists(languagesDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(languagesDirectory, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                yield return file;
        }

        // Legacy location: language files next to the executable.
        foreach (var file in Directory.EnumerateFiles(directory, "lang-*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            yield return file;
    }

    private static string? FindLanguageFile(string directory, string code)
    {
        try
        {
            if (!Directory.Exists(directory))
                return null;

            foreach (var file in EnumerateLanguageFiles(directory))
            {
                if (ExtractCode(file).Equals(code, StringComparison.OrdinalIgnoreCase))
                    return file;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ignore unreadable folders and fall back to English.
        }
        return null;
    }

    private static string? DetectSystemLanguage()
    {
        var culture = CultureInfo.CurrentUICulture;
        var code = culture.TwoLetterISOLanguageName;
        if (string.IsNullOrWhiteSpace(code) || code.Equals("iv", StringComparison.OrdinalIgnoreCase))
            return null;
        return code;
    }
}
