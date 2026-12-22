// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

/// <summary>User interface theme selection.</summary>
public static class ThemeModes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    /// <summary>Normalizes a theme value; unknown or missing values follow the system theme.</summary>
    public static string Normalize(string? theme)
    {
        switch (theme?.Trim().ToLowerInvariant())
        {
            case Light:
                return Light;
            case Dark:
                return Dark;
            default:
                return System;
        }
    }
}
