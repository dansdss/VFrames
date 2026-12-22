// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Text;

namespace VFrames.Cli;

/// <summary>Result of resolving command line inputs into concrete video files.</summary>
public sealed record CliInputResolution(
    IReadOnlyList<string> Files,
    string? ErrorKey = null,
    (string Key, object? Value)[]? ErrorArgs = null);

/// <summary>Expands files and folders given on the command line and parses interactive input.</summary>
public static class CliInputs
{
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".mkv", ".avi", ".webm", ".m4v", ".wmv", ".flv", ".ts",
        ".mpg", ".mpeg", ".mts", ".m2ts", ".3gp", ".ogv"
    };

    public static bool IsVideoFile(string path) => VideoExtensions.Contains(Path.GetExtension(path));

    /// <summary>
    /// Resolves input paths. Files are kept as-is (deduplicated), and folders contribute the video
    /// files directly inside them in name order. Returns an error key when a path is missing or a
    /// folder contains no videos.
    /// </summary>
    public static CliInputResolution Resolve(IReadOnlyList<string> inputs)
    {
        var files = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddUnique(string path)
        {
            var fullPath = Path.GetFullPath(path);
            if (seen.Add(fullPath))
                files.Add(fullPath);
        }

        foreach (var input in inputs)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new CliInputResolution(files, "error.input_path_not_found", new[] { ("path", (object?)input) });

            var fullPath = Path.GetFullPath(input.Trim());
            if (File.Exists(fullPath))
            {
                AddUnique(fullPath);
                continue;
            }

            if (Directory.Exists(fullPath))
            {
                var videos = Directory.EnumerateFiles(fullPath, "*", SearchOption.TopDirectoryOnly)
                    .Where(IsVideoFile)
                    .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (videos.Count == 0)
                    return new CliInputResolution(files, "error.no_videos_in_folder", new[] { ("path", (object?)input) });

                foreach (var video in videos)
                    AddUnique(video);
                continue;
            }

            return new CliInputResolution(files, "error.input_path_not_found", new[] { ("path", (object?)input) });
        }

        return new CliInputResolution(files);
    }

    /// <summary>
    /// Splits one line typed or dropped into the console into paths. Quoted paths may contain spaces
    /// and several quoted paths may be separated by whitespace. A line that is itself an existing
    /// file or folder path is kept whole.
    /// </summary>
    public static IReadOnlyList<string> SplitInputLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return Array.Empty<string>();

        var trimmed = line.Trim();
        if (File.Exists(trimmed) || Directory.Exists(trimmed))
            return new[] { trimmed };

        var results = new List<string>();
        var current = new StringBuilder();
        var quote = '\0';

        void Flush()
        {
            if (current.Length == 0)
                return;
            results.Add(current.ToString());
            current.Clear();
        }

        foreach (var ch in trimmed)
        {
            if (quote != '\0')
            {
                if (ch == quote)
                    quote = '\0';
                else
                    current.Append(ch);
            }
            else if (ch is '"' or '\'')
            {
                quote = ch;
            }
            else if (char.IsWhiteSpace(ch))
            {
                Flush();
            }
            else
            {
                current.Append(ch);
            }
        }
        Flush();

        return results;
    }
}
