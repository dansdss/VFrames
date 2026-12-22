// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using VFrames.Core;

namespace VFrames.Tests;

public class MessagesTests
{
    [Fact]
    public void Load_English_ReturnsEmbeddedMessagesAndFormatsPlaceholders()
    {
        using var temp = new TempDirectory();
        var messages = Messages.Load("en", temp.Path);

        Assert.Equal("en", messages.LanguageCode);
        Assert.Equal("Extract frames", messages.Get("gui.extract"));
        Assert.Equal(
            "Extracted 3 frame(s) from clip.mp4 to C:\\out",
            messages.Format("cli.done", ("frames", 3), ("video", "clip.mp4"), ("folder", @"C:\out")));
    }

    [Fact]
    public void Get_ReturnsKey_WhenMessageIsMissing()
    {
        using var temp = new TempDirectory();
        var messages = Messages.Load("en", temp.Path);

        Assert.Equal("no.such.key", messages.Get("no.such.key"));
    }

    [Fact]
    public void ExternalLanguage_OverridesKeysAndFallsBackToEnglish()
    {
        using var temp = new TempDirectory();
        var languagesDirectory = Path.Combine(temp.Path, "languages");
        Directory.CreateDirectory(languagesDirectory);
        File.WriteAllText(
            Path.Combine(languagesDirectory, "xx.json"),
            """
            {
              "language.name": "Testish",
              "gui.extract": "Extract now!",
              "gui.cancel": ""
            }
            """);

        var languages = Messages.GetAvailableLanguages(temp.Path);
        Assert.Contains(languages, l => l.Code == "en" && l.NativeName == "English");
        var testish = Assert.Single(languages, l => l.Code == "xx");
        Assert.Equal("Testish", testish.NativeName);
        Assert.Equal("Testish", testish.ToString());

        var messages = Messages.Load("xx", temp.Path);
        Assert.Equal("xx", messages.LanguageCode);
        Assert.Equal("Extract now!", messages.Get("gui.extract"));
        Assert.Equal("Cancel", messages.Get("gui.cancel")); // empty translation falls back to English
        Assert.Equal("Log:", messages.Get("gui.log"));       // missing key falls back to English
    }

    [Fact]
    public void ExternalLanguage_CodeMatchingIsCaseInsensitive()
    {
        using var temp = new TempDirectory();
        var languagesDirectory = Path.Combine(temp.Path, "languages");
        Directory.CreateDirectory(languagesDirectory);
        File.WriteAllText(
            Path.Combine(languagesDirectory, "UK.json"),
            """{ "language.name": "Українська", "gui.extract": "Видобути кадри" }""");

        var messages = Messages.Load("uk", temp.Path);

        Assert.Equal("Видобути кадри", messages.Get("gui.extract"));
        Assert.Equal("Cancel", messages.Get("gui.cancel"));
    }

    [Fact]
    public void UnknownLanguage_FallsBackToEnglishAndWarns()
    {
        using var temp = new TempDirectory();
        var warnings = new List<string>();

        var messages = Messages.Load("zz", temp.Path, warnings.Add);

        Assert.Equal("en", messages.LanguageCode);
        var warning = Assert.Single(warnings);
        Assert.Contains("zz", warning);
    }

    [Fact]
    public void InvalidLanguageFile_IsSkippedInTheListAndFallsBackWithWarning()
    {
        using var temp = new TempDirectory();
        var languagesDirectory = Path.Combine(temp.Path, "languages");
        Directory.CreateDirectory(languagesDirectory);
        File.WriteAllText(Path.Combine(languagesDirectory, "bad.json"), "{ this is not json");

        var languages = Messages.GetAvailableLanguages(temp.Path);
        Assert.Equal(new[] { "en" }, languages.Select(l => l.Code).ToArray());

        var warnings = new List<string>();
        var messages = Messages.Load("bad", temp.Path, warnings.Add);
        Assert.Equal("en", messages.LanguageCode);
        var warning = Assert.Single(warnings);
        Assert.Contains("bad.json", warning);
    }

    [Fact]
    public void EmbeddedEnglishFile_DoesNotCreateDuplicateLanguage()
    {
        using var temp = new TempDirectory();
        var languagesDirectory = Path.Combine(temp.Path, "languages");
        Directory.CreateDirectory(languagesDirectory);
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, "languages", "en.json"),
            Path.Combine(languagesDirectory, "en.json"));

        var languages = Messages.GetAvailableLanguages(temp.Path);

        Assert.Equal(new[] { "en" }, languages.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void LegacyRootLanguageFile_IsStillAccepted()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(
            Path.Combine(temp.Path, "lang-xx.json"),
            """{ "language.name": "Testish", "gui.extract": "Legacy extract" }""");

        var messages = Messages.Load("xx", temp.Path);
        var languages = Messages.GetAvailableLanguages(temp.Path);

        Assert.Equal("Legacy extract", messages.Get("gui.extract"));
        Assert.Equal("Testish", Assert.Single(languages, l => l.Code == "xx").NativeName);
    }

    [Fact]
    public void LanguagesFolder_TakesPrecedenceOverLegacyRootFile()
    {
        using var temp = new TempDirectory();
        var languagesDirectory = Path.Combine(temp.Path, "languages");
        Directory.CreateDirectory(languagesDirectory);
        File.WriteAllText(
            Path.Combine(languagesDirectory, "xx.json"),
            """{ "language.name": "Folder", "gui.extract": "Folder extract" }""");
        File.WriteAllText(
            Path.Combine(temp.Path, "lang-xx.json"),
            """{ "language.name": "Legacy", "gui.extract": "Legacy extract" }""");

        var messages = Messages.Load("xx", temp.Path);
        var languages = Messages.GetAvailableLanguages(temp.Path);

        Assert.Equal("Folder extract", messages.Get("gui.extract"));
        Assert.Equal("Folder", Assert.Single(languages, l => l.Code == "xx").NativeName);
    }

    [Fact]
    public void KeyMessages_ArePresentInEnglishCatalog()
    {
        using var temp = new TempDirectory();
        var messages = Messages.Load("en", temp.Path);

        foreach (var key in new[] { "app.name", "app.version", "gui.title", "cli.usage", "error.ffmpeg_not_found", "language.name" })
            Assert.False(string.IsNullOrWhiteSpace(messages.Get(key)));
    }

    [Theory]
    [InlineData("uk", "Українська", "Видобути кадри")]
    [InlineData("es", "Español", "Extraer fotogramas")]
    [InlineData("de", "Deutsch", "Bilder extrahieren")]
    public void BundledCatalogs_AreCompleteAndLoad(string code, string nativeName, string extractText)
    {
        var languagesDirectory = Path.Combine(AppContext.BaseDirectory, "languages");
        var english = ReadCatalog(Path.Combine(languagesDirectory, "en.json"));
        var translated = ReadCatalog(Path.Combine(languagesDirectory, code + ".json"));

        Assert.Equal(english.Keys.OrderBy(k => k, StringComparer.Ordinal), translated.Keys.OrderBy(k => k, StringComparer.Ordinal));
        foreach (var key in english.Keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(translated[key]), $"Empty {code} value for {key}");
            Assert.Equal(Placeholders(english[key]), Placeholders(translated[key]));
        }

        var messages = Messages.Load(code, AppContext.BaseDirectory);
        Assert.Equal(code, messages.LanguageCode);
        Assert.Equal(nativeName, messages.Get("language.name"));
        Assert.Equal(extractText, messages.Get("gui.extract"));
        Assert.Equal(nativeName, Assert.Single(Messages.GetAvailableLanguages(AppContext.BaseDirectory), l => l.Code == code).NativeName);
        foreach (var other in new[] { "en", "uk", "es", "de" })
            Assert.False(string.IsNullOrWhiteSpace(messages.Get("language." + other)), $"Missing language.{other} display name in {code}");
    }

    [Fact]
    public void LanguageDisplayNames_UseCurrentInterfaceLanguage()
    {
        var directory = AppContext.BaseDirectory;
        var languages = Messages.GetAvailableLanguages(directory);
        var english = Messages.Load("en", directory);
        var ukrainian = Messages.Load("uk", directory);
        var spanish = Messages.Load("es", directory);
        var german = Messages.Load("de", directory);

        Assert.Equal(new[] { "English", "German", "Spanish", "Ukrainian" }, languages.Select(english.GetLanguageDisplayName).ToArray());
        Assert.Equal(new[] { "Англійська", "Німецька", "Іспанська", "Українська" }, languages.Select(ukrainian.GetLanguageDisplayName).ToArray());
        Assert.Equal(new[] { "Inglés", "Alemán", "Español", "Ucraniano" }, languages.Select(spanish.GetLanguageDisplayName).ToArray());
        Assert.Equal(new[] { "Englisch", "Deutsch", "Spanisch", "Ukrainisch" }, languages.Select(german.GetLanguageDisplayName).ToArray());
    }

    [Fact]
    public void LanguageDisplayName_FallsBackToNativeName_ForNewLanguageWithoutTranslation()
    {
        var english = Messages.Load("en", AppContext.BaseDirectory);
        var future = new LanguageOption("fr", "Français");

        Assert.Equal("Français", english.GetLanguageDisplayName(future));
    }

    private static Dictionary<string, string> ReadCatalog(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? string.Empty);
    }

    private static string[] Placeholders(string text) =>
        Regex.Matches(text, @"\{[A-Za-z_]+\}")
            .Select(match => match.Value)
            .Distinct()
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "VFrames-tests-" + Guid.NewGuid().ToString("N"));

        public TempDirectory() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); } catch { /* best effort cleanup */ }
        }
    }
}
