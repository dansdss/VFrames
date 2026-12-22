// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

/// <summary>
/// Converts the user-facing JPEG quality percentage (1-100, higher is better) to FFmpeg's MJPEG
/// quantizer scale passed with -q:v (2-31, lower is better).
/// </summary>
public static class JpegQuality
{
    public const int MinPercent = 1;
    public const int MaxPercent = 100;
    public const int DefaultPercent = 100;

    public const int MinQuantizer = 2;
    public const int MaxQuantizer = 31;

    /// <summary>Marker written to settings.json to distinguish percentages from legacy -q:v values.</summary>
    public const string Unit = "percent";

    public static bool IsValidPercent(int percent) => percent is >= MinPercent and <= MaxPercent;

    /// <summary>Maps 100% to the best FFmpeg quantizer (2) and 1% to the worst (31).</summary>
    public static int ToQuantizer(int percent)
    {
        if (!IsValidPercent(percent))
            throw new ArgumentOutOfRangeException(nameof(percent), $"JPEG quality percentage must be between {MinPercent} and {MaxPercent}.");

        var quantizer = (int)Math.Round(
            MaxQuantizer - percent * (MaxQuantizer - MinQuantizer) / (double)MaxPercent,
            MidpointRounding.AwayFromZero);
        return Math.Clamp(quantizer, MinQuantizer, MaxQuantizer);
    }

    /// <summary>Converts a legacy settings value stored as an FFmpeg quantizer (2-31) to a percentage.</summary>
    public static int FromLegacyQuantizer(int quantizer)
    {
        if (quantizer < MinQuantizer || quantizer > MaxQuantizer)
            return DefaultPercent;

        var percent = (int)Math.Round(
            (MaxQuantizer - quantizer) * MaxPercent / (double)(MaxQuantizer - MinQuantizer),
            MidpointRounding.AwayFromZero);
        return Math.Clamp(percent, MinPercent, MaxPercent);
    }
}
