// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

/// <summary>How the output frame rate is chosen.</summary>
public enum FrameRateMode
{
    /// <summary>Use the frames-per-second value chosen by the user.</summary>
    Custom,

    /// <summary>Use the frame rate reported by the video container.</summary>
    Source,

    /// <summary>
    /// Follow each next distinct decoded frame in order, dropping consecutive duplicate frames
    /// and without resampling.
    /// </summary>
    Auto
}

public static class FrameRateModes
{
    /// <summary>Parses custom, source, or auto (case-insensitive).</summary>
    public static bool TryParse(string? value, out FrameRateMode mode)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "custom":
                mode = FrameRateMode.Custom;
                return true;
            case "source":
                mode = FrameRateMode.Source;
                return true;
            case "auto":
                mode = FrameRateMode.Auto;
                return true;
            default:
                mode = FrameRateMode.Custom;
                return false;
        }
    }

    public static string Code(FrameRateMode mode) => mode switch
    {
        FrameRateMode.Source => "source",
        FrameRateMode.Auto => "auto",
        _ => "custom"
    };
}
