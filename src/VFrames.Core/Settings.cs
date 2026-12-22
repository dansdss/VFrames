// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Text;
using System.Text.Json;

namespace VFrames.Core;

/// <summary>User settings stored in settings.json inside the program folder.</summary>
public sealed class Settings
{
    public string? OutputLocation { get; set; }

    public string Mode { get; set; } = "custom";

    public double Fps { get; set; } = 1.0;

    public string Format { get; set; } = "jpg";

    public int Width { get; set; }

    public int Height { get; set; }

    /// <summary>JPEG quality percentage (1-100, higher is better); ignored for PNG.</summary>
    public int Quality { get; set; } = JpegQuality.DefaultPercent;

    /// <summary>Unit of <see cref="Quality"/>. Missing in older settings files, where quality was FFmpeg's -q:v.</summary>
    public string QualityUnit { get; set; } = JpegQuality.Unit;

    public string? Language { get; set; }

    /// <summary>"system" follows the Windows app theme; "light" and "dark" are explicit choices.</summary>
    public string Theme { get; set; } = ThemeModes.System;

    public int WindowWidth { get; set; }

    public int WindowHeight { get; set; }

    public bool WindowMaximized { get; set; }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>Loads settings; missing files return defaults, invalid files return defaults and an error text.</summary>
    public static Settings Load(string path, out string? error)
    {
        error = null;
        try
        {
            if (!File.Exists(path))
                return new Settings();

            var json = File.ReadAllText(path, Encoding.UTF8);
            var qualityIsPercent = false;
            using (var document = JsonDocument.Parse(json))
            {
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("qualityUnit", out var unit)
                    && unit.ValueKind == JsonValueKind.String
                    && string.Equals(unit.GetString(), JpegQuality.Unit, StringComparison.OrdinalIgnoreCase))
                {
                    qualityIsPercent = true;
                }
            }

            var settings = JsonSerializer.Deserialize<Settings>(json, SerializerOptions) ?? new Settings();
            settings.Normalize(qualityIsPercent);
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            error = ex.Message;
            return new Settings();
        }
    }

    public bool TrySave(string path, out string? error)
    {
        error = null;
        try
        {
            Normalize();
            var json = JsonSerializer.Serialize(this, SerializerOptions);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            error = ex.Message;
            return false;
        }
    }

    private void Normalize(bool qualityIsPercent = true)
    {
        Mode = FrameRateModes.Code(FrameRateModes.TryParse(Mode, out var parsedMode) ? parsedMode : FrameRateMode.Custom);

        if (double.IsNaN(Fps) || double.IsInfinity(Fps) || Fps < 0.001 || Fps > 1000)
            Fps = 1.0;

        Format = FrameFormats.Code(FrameFormats.TryParse(Format, out var parsedFormat) ? parsedFormat : FrameFormat.Jpg);

        if (!OutputSize.IsValid(Width, Height))
        {
            Width = OutputSize.Auto;
            Height = OutputSize.Auto;
        }

        if (!qualityIsPercent)
            Quality = JpegQuality.FromLegacyQuantizer(Quality);
        else if (!JpegQuality.IsValidPercent(Quality))
            Quality = JpegQuality.DefaultPercent;
        QualityUnit = JpegQuality.Unit;

        OutputLocation = string.IsNullOrWhiteSpace(OutputLocation) ? null : OutputLocation.Trim();
        Language = string.IsNullOrWhiteSpace(Language) ? null : Language.Trim();
        Theme = ThemeModes.Normalize(Theme);

        if (WindowWidth < 400 || WindowHeight < 300)
        {
            WindowWidth = 0;
            WindowHeight = 0;
            WindowMaximized = false;
        }
    }
}
