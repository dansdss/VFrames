// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

public static class OutputPaths
{
    /// <summary>The default output location: the program folder itself.</summary>
    public static string DefaultLocation(string? appDirectory = null)
    {
        var directory = string.IsNullOrWhiteSpace(appDirectory) ? AppContext.BaseDirectory : appDirectory!;
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
    }

    /// <summary>
    /// Resolves where frames for one video are stored:
    /// &lt;output location&gt;\&lt;video name&gt;_frames.
    /// An empty output location means the default location (the program folder).
    /// </summary>
    public static string ResolveFramesFolder(string? outputLocation, string inputPath, string? defaultLocation = null)
    {
        var location = string.IsNullOrWhiteSpace(outputLocation)
            ? DefaultLocation(defaultLocation)
            : Path.GetFullPath(outputLocation.Trim());
        var videoName = SanitizeFolderName(Path.GetFileNameWithoutExtension(inputPath));
        return Path.Combine(location, videoName + "_frames");
    }

    public static string SanitizeFolderName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "video";

        var invalidChars = Path.GetInvalidFileNameChars();
        var characters = name.Select(c => invalidChars.Contains(c) || c < 32 ? '_' : c).ToArray();
        var result = new string(characters).Trim().TrimEnd('.', ' ');
        return string.IsNullOrWhiteSpace(result) ? "video" : result;
    }
}
