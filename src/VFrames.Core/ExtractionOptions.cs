// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

/// <summary>Resolved settings for extracting frames from a single video.</summary>
public sealed record ExtractionOptions
{
    public required string InputPath { get; init; }

    /// <summary>Folder where frames are written (for example &lt;location&gt;\clip_frames).</summary>
    public required string OutputFolder { get; init; }

    /// <summary>How the output frame rate is chosen.</summary>
    public FrameRateMode Mode { get; init; } = FrameRateMode.Custom;

    /// <summary>Frames per second used in Custom mode; ignored in Source and Auto modes.</summary>
    public double Fps { get; init; } = 1.0;


    public FrameFormat Format { get; init; } = FrameFormat.Jpg;

    /// <summary>Output width in pixels; 0 together with Height 0 keeps the original size.</summary>
    public int Width { get; init; }

    /// <summary>Output height in pixels; 0 together with Width 0 keeps the original size.</summary>
    public int Height { get; init; }

    /// <summary>JPEG quality percentage (1-100, higher is better); ignored for PNG.</summary>
    public int Quality { get; init; } = JpegQuality.DefaultPercent;
}
