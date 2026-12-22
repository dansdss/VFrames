// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

public enum FrameFormat
{
    Jpg,
    Png
}

public static class FrameFormats
{
    /// <summary>Parses jpg, jpeg, or png (case-insensitive).</summary>
    public static bool TryParse(string? value, out FrameFormat format)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "jpg":
            case "jpeg":
                format = FrameFormat.Jpg;
                return true;
            case "png":
                format = FrameFormat.Png;
                return true;
            default:
                format = FrameFormat.Jpg;
                return false;
        }
    }

    public static string Extension(FrameFormat format) => format == FrameFormat.Png ? "png" : "jpg";

    public static string DisplayName(FrameFormat format) => format == FrameFormat.Png ? "PNG" : "JPG";

    public static string Code(FrameFormat format) => format == FrameFormat.Png ? "png" : "jpg";
}
