// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using VFrames.Core;

namespace VFrames.Tests;

public class SettingsTests
{
    [Fact]
    public void Load_MissingFile_ReturnsDefaultsWithoutError()
    {
        using var temp = new TempDirectory();

        var settings = Settings.Load(Path.Combine(temp.Path, "settings.json"), out var error);

        Assert.Null(error);
        Assert.Null(settings.OutputLocation);
        Assert.Equal("custom", settings.Mode);
        Assert.Equal(1.0, settings.Fps);
        Assert.Equal("jpg", settings.Format);
        Assert.Equal(0, settings.Width);
        Assert.Equal(0, settings.Height);
        Assert.Equal(100, settings.Quality);
        Assert.Equal("percent", settings.QualityUnit);
        Assert.Null(settings.Language);
        Assert.Equal("system", settings.Theme);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllValues()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        var original = new Settings
        {
            OutputLocation = @"D:\frames",
            Mode = "source",
            Fps = 2.5,
            Format = "png",
            Width = 640,
            Height = 360,
            Quality = 85,
            Language = "uk",
            Theme = "dark",
            WindowWidth = 900,
            WindowHeight = 700,
            WindowMaximized = true
        };

        Assert.True(original.TrySave(path, out var saveError));
        Assert.Null(saveError);

        var loaded = Settings.Load(path, out var loadError);
        Assert.Null(loadError);
        Assert.Equal(original.OutputLocation, loaded.OutputLocation);
        Assert.Equal("source", loaded.Mode);
        Assert.Equal(2.5, loaded.Fps);
        Assert.Equal("png", loaded.Format);
        Assert.Equal(640, loaded.Width);
        Assert.Equal(360, loaded.Height);
        Assert.Equal(85, loaded.Quality);
        Assert.Equal("percent", loaded.QualityUnit);
        Assert.Equal("uk", loaded.Language);
        Assert.Equal("dark", loaded.Theme);
        Assert.Equal(900, loaded.WindowWidth);
        Assert.Equal(700, loaded.WindowHeight);
        Assert.True(loaded.WindowMaximized);
    }

    [Fact]
    public void Load_InvalidJson_ReturnsDefaultsAndError()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(path, "{ not valid json");

        var settings = Settings.Load(path, out var error);

        Assert.NotNull(error);
        Assert.Equal("custom", settings.Mode);
        Assert.Equal(1.0, settings.Fps);
        Assert.Equal("jpg", settings.Format);
    }

    [Fact]
    public void Load_OutOfRangeValues_AreNormalized()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(path, """
            {
              "outputLocation": "   ",
              "mode": "bogus",
              "fps": -5,
              "format": "bmp",
              "width": -10,
              "height": 500,
              "qualityUnit": "percent",
              "quality": 101,
              "language": "  ",
              "theme": "neon",
              "windowWidth": 100,
              "windowHeight": 100,
              "windowMaximized": true
            }
            """);

        var settings = Settings.Load(path, out var error);

        Assert.Null(error);
        Assert.Null(settings.OutputLocation);
        Assert.Equal("custom", settings.Mode);
        Assert.Equal(1.0, settings.Fps);
        Assert.Equal("jpg", settings.Format);
        Assert.Equal(0, settings.Width);
        Assert.Equal(0, settings.Height);
        Assert.Equal(100, settings.Quality);
        Assert.Null(settings.Language);
        Assert.Equal("system", settings.Theme);
        Assert.Equal(0, settings.WindowWidth);
        Assert.Equal(0, settings.WindowHeight);
        Assert.False(settings.WindowMaximized);
    }

    [Fact]
    public void Load_LegacyWidthOnlySettings_BecomeAutomaticSize()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(path, """
            {
              "width": 1280
            }
            """);

        var settings = Settings.Load(path, out var error);

        Assert.Null(error);
        Assert.Equal(0, settings.Width);
        Assert.Equal(0, settings.Height);
    }

    [Fact]
    public void Load_LegacyQuantizerQuality_IsConvertedToPercent()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(path, """
            {
              "outputLocation": "D:\\frames",
              "fps": 60,
              "format": "png",
              "quality": 5
            }
            """);

        var settings = Settings.Load(path, out var error);

        Assert.Null(error);
        Assert.Equal(90, settings.Quality);
        Assert.Equal("percent", settings.QualityUnit);
        Assert.True(settings.TrySave(path, out _));

        var reloaded = Settings.Load(path, out var reloadError);
        Assert.Null(reloadError);
        Assert.Equal(90, reloaded.Quality);
    }

    [Theory]
    [InlineData(null, "system")]
    [InlineData("", "system")]
    [InlineData("bogus", "system")]
    [InlineData("system", "system")]
    [InlineData("light", "light")]
    [InlineData(" DARK ", "dark")]
    public void ThemeModes_Normalize(string? value, string expected)
    {
        Assert.Equal(expected, ThemeModes.Normalize(value));
    }

    [Fact]
    public void Load_SettingsWithoutTheme_UsesSystemTheme()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(path, """{ "language": "uk" }""");

        var settings = Settings.Load(path, out var error);

        Assert.Null(error);
        Assert.Equal("system", settings.Theme);
    }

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
