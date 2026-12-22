// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

/// <summary>
/// Output frame dimensions. Width 0 and height 0 mean the video's original size; any other valid
/// combination requires both values to be between 1 and <see cref="MaxDimension"/>.
/// </summary>
public static class OutputSize
{
    public const int Auto = 0;
    public const int MaxDimension = 16384;

    public static bool IsAuto(int width, int height) => width == Auto && height == Auto;

    public static bool IsValidCustom(int width, int height) =>
        width > 0 && height > 0 && width <= MaxDimension && height <= MaxDimension;

    public static bool IsValid(int width, int height) => IsAuto(width, height) || IsValidCustom(width, height);
}
