// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using VFrames.Core;

namespace VFrames.Tests;

public class OutputPathsTests
{
    [Fact]
    public void ResolveFramesFolder_CreatesVideoNamedFolderInsideOutputLocation()
    {
        var result = OutputPaths.ResolveFramesFolder(@"C:\out", @"C:\videos\holiday.mp4", @"C:\app");

        Assert.Equal(Path.Combine(Path.GetFullPath(@"C:\out"), "holiday_frames"), result);
    }

    [Fact]
    public void ResolveFramesFolder_BlankOutputLocation_UsesDefaultLocation()
    {
        var result = OutputPaths.ResolveFramesFolder("   ", @"D:\clips\clip.mov", @"C:\Work\VFrames");

        Assert.Equal(Path.Combine(Path.GetFullPath(@"C:\Work\VFrames"), "clip_frames"), result);
    }

    [Fact]
    public void ResolveFramesFolder_NullOutputLocation_UsesDefaultLocation()
    {
        var result = OutputPaths.ResolveFramesFolder(null, @"D:\clips\clip.mov", @"C:\app");

        Assert.Equal(Path.Combine(Path.GetFullPath(@"C:\app"), "clip_frames"), result);
    }

    [Fact]
    public void ResolveFramesFolder_KeepsDotsInsideVideoName()
    {
        var result = OutputPaths.ResolveFramesFolder(@"C:\out", @"C:\videos\my.holiday.2026.mp4", @"C:\app");

        Assert.Equal(Path.Combine(Path.GetFullPath(@"C:\out"), "my.holiday.2026_frames"), result);
    }

    [Theory]
    [InlineData("", "video")]
    [InlineData("   ", "video")]
    [InlineData("clip", "clip")]
    [InlineData("  clip.  ", "clip")]
    public void SanitizeFolderName_HandlesBlankAndTrailingCharacters(string input, string expected)
    {
        Assert.Equal(expected, OutputPaths.SanitizeFolderName(input));
    }

    [Fact]
    public void SanitizeFolderName_ReplacesInvalidCharacters()
    {
        var sanitized = OutputPaths.SanitizeFolderName("bad:name?*");

        Assert.Equal("bad_name__", sanitized);
        Assert.DoesNotContain(':', sanitized);
        Assert.DoesNotContain('?', sanitized);
        Assert.DoesNotContain('*', sanitized);
    }

    [Fact]
    public void DefaultLocation_TrimsTrailingSeparator()
    {
        var result = OutputPaths.DefaultLocation(@"C:\Work\VFrames\");

        Assert.Equal(Path.GetFullPath(@"C:\Work\VFrames"), result);
        Assert.False(result.EndsWith(Path.DirectorySeparatorChar));
    }
}
