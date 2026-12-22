// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

public static class FfmpegLocator
{
    /// <summary>
    /// Locates ffmpeg: an explicit path first, then the program folder, then the PATH environment variable.
    /// Returns null when nothing is found.
    /// </summary>
    public static string? Find(string? explicitPath = null, string? appDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            var trimmed = explicitPath.Trim().Trim('"');
            return File.Exists(trimmed) ? Path.GetFullPath(trimmed) : null;
        }

        var directory = string.IsNullOrWhiteSpace(appDirectory) ? AppContext.BaseDirectory : appDirectory!;
        var local = FindInDirectory(directory);
        if (local != null)
            return local;

        string? pathVariable;
        try
        {
            pathVariable = Environment.GetEnvironmentVariable("PATH");
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(pathVariable))
            return null;

        foreach (var entry in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = FindInDirectory(entry.Trim().Trim('"'));
            if (candidate != null)
                return candidate;
        }

        return null;
    }

    private static string? FindInDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            return null;

        try
        {
            if (!Directory.Exists(directory))
                return null;

            foreach (var fileName in new[] { "ffmpeg.exe", "ffmpeg" })
            {
                var candidate = Path.Combine(directory, fileName);
                if (File.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Invalid PATH entries are ignored.
        }

        return null;
    }
}
