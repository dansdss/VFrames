// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using VFrames.Cli;

namespace VFrames.Tests;

public class CliInputsTests
{
    [Theory]
    [InlineData("clip.mp4", true)]
    [InlineData("clip.MOV", true)]
    [InlineData("clip.mkv", true)]
    [InlineData("clip.m2ts", true)]
    [InlineData("clip.txt", false)]
    [InlineData("clip", false)]
    public void IsVideoFile_MatchesKnownExtensions(string path, bool expected)
    {
        Assert.Equal(expected, CliInputs.IsVideoFile(path));
    }

    [Fact]
    public void SplitInputLine_Empty_ReturnsNoPaths()
    {
        Assert.Empty(CliInputs.SplitInputLine(null));
        Assert.Empty(CliInputs.SplitInputLine("   "));
    }

    [Fact]
    public void SplitInputLine_ParsesQuotedAndUnquotedPaths()
    {
        Assert.Equal(
            new[] { @"C:\videos\a.mp4", @"C:\videos\b.mov" },
            CliInputs.SplitInputLine("\"C:\\videos\\a.mp4\" \"C:\\videos\\b.mov\""));
        Assert.Equal(
            new[] { @"C:\videos\b.mov", @"C:\videos\a.mp4" },
            CliInputs.SplitInputLine("  C:\\videos\\b.mov   C:\\videos\\a.mp4 "));
    }

    [Fact]
    public void SplitInputLine_ExistingPathWithSpaces_IsKeptWhole()
    {
        using var temp = new TempDirectory();
        var folder = Path.Combine(temp.Path, "My Videos");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "clip one.mp4");
        File.WriteAllBytes(file, Array.Empty<byte>());

        Assert.Equal(new[] { file }, CliInputs.SplitInputLine(file));
        Assert.Equal(new[] { folder }, CliInputs.SplitInputLine(folder));
    }

    [Fact]
    public void Resolve_Folder_ExpandsTopLevelVideosInNameOrder()
    {
        using var temp = new TempDirectory();
        File.WriteAllBytes(Path.Combine(temp.Path, "b.mp4"), Array.Empty<byte>());
        File.WriteAllBytes(Path.Combine(temp.Path, "A.mov"), Array.Empty<byte>());
        File.WriteAllText(Path.Combine(temp.Path, "notes.txt"), "x");
        var nested = Path.Combine(temp.Path, "nested");
        Directory.CreateDirectory(nested);
        File.WriteAllBytes(Path.Combine(nested, "inner.mp4"), Array.Empty<byte>());

        var resolved = CliInputs.Resolve(new[] { temp.Path });

        Assert.Null(resolved.ErrorKey);
        Assert.Equal(
            new[] { Path.Combine(temp.Path, "A.mov"), Path.Combine(temp.Path, "b.mp4") },
            resolved.Files);
    }

    [Fact]
    public void Resolve_MissingPath_ReportsErrorWithPath()
    {
        using var temp = new TempDirectory();
        var missing = Path.Combine(temp.Path, "missing.mp4");

        var resolved = CliInputs.Resolve(new[] { missing });

        Assert.Equal("error.input_path_not_found", resolved.ErrorKey);
        Assert.Contains(resolved.ErrorArgs!, arg => arg.Key == "path" && (string?)arg.Value == missing);
    }

    [Fact]
    public void Resolve_FolderWithoutVideos_ReportsErrorWithPath()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "notes.txt"), "x");

        var resolved = CliInputs.Resolve(new[] { temp.Path });

        Assert.Equal("error.no_videos_in_folder", resolved.ErrorKey);
        Assert.Contains(resolved.ErrorArgs!, arg => arg.Key == "path" && (string?)arg.Value == temp.Path);
    }

    [Fact]
    public void Resolve_DuplicateFiles_AreListedOnce()
    {
        using var temp = new TempDirectory();
        var video = Path.Combine(temp.Path, "clip.mp4");
        File.WriteAllBytes(video, Array.Empty<byte>());

        var resolved = CliInputs.Resolve(new[] { video, temp.Path, video.ToUpperInvariant() });

        Assert.Null(resolved.ErrorKey);
        Assert.Equal(new[] { Path.GetFullPath(video) }, resolved.Files);
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "VFrames-tests-" + Guid.NewGuid().ToString("N"));

        public TempDirectory() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); } catch { /* best effort cleanup */ }
        }
    }
}
