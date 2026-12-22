// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using VFrames.Cli;
using VFrames.Core;

namespace VFrames.Tests;

public class CliOptionsTests
{
    [Fact]
    public void Parse_InputOnly_UsesDefaults()
    {
        var options = CliOptions.Parse(new[] { "video.mp4" });

        Assert.Null(options.ErrorKey);
        Assert.Equal(new[] { "video.mp4" }, options.Inputs);
        Assert.Null(options.OutputLocation);
        Assert.Equal(1.0, options.Fps);
        Assert.Equal(FrameRateMode.Custom, options.Mode);
        Assert.Equal(FrameFormat.Jpg, options.Format);
        Assert.Equal(0, options.Width);
        Assert.Equal(0, options.Height);
        Assert.Equal(100, options.Quality);
        Assert.Null(options.Language);
        Assert.Null(options.FfmpegPath);
        Assert.False(options.ShowHelp);
        Assert.False(options.ShowVersion);
    }

    [Fact]
    public void Parse_AllOptions_ParsesValuesAndMultipleInputs()
    {
        var options = CliOptions.Parse(new[]
        {
            "a.mp4", "b.mov", "-o", @"D:\out", "--fps", "2.5", "--mode", "source", "--format", "png",
            "--width", "640", "--height", "360", "--quality", "85", "--lang", "uk", "--ffmpeg", @"C:\tools\ffmpeg.exe"
        });

        Assert.Null(options.ErrorKey);
        Assert.Equal(new[] { "a.mp4", "b.mov" }, options.Inputs);
        Assert.Equal(@"D:\out", options.OutputLocation);
        Assert.Equal(2.5, options.Fps);
        Assert.Equal(FrameRateMode.Source, options.Mode);
        Assert.Equal(FrameFormat.Png, options.Format);
        Assert.Equal(640, options.Width);
        Assert.Equal(360, options.Height);
        Assert.Equal(85, options.Quality);
        Assert.Equal("uk", options.Language);
        Assert.Equal(@"C:\tools\ffmpeg.exe", options.FfmpegPath);
    }

    [Fact]
    public void Parse_InlineValues_AreSupported()
    {
        var options = CliOptions.Parse(new[]
        {
            "video.mp4", "--output=out", "--fps=0.5", "--mode=auto", "--format=jpeg", "--width=1280", "--height=720", "--quality=90"
        });

        Assert.Null(options.ErrorKey);
        Assert.Equal("out", options.OutputLocation);
        Assert.Equal(0.5, options.Fps);
        Assert.Equal(FrameRateMode.Auto, options.Mode);
        Assert.Equal(FrameFormat.Jpg, options.Format);
        Assert.Equal(1280, options.Width);
        Assert.Equal(720, options.Height);
        Assert.Equal(90, options.Quality);
    }

    [Fact]
    public void Parse_CommaDecimalFps_IsAccepted()
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--fps", "0,5" });

        Assert.Null(options.ErrorKey);
        Assert.Equal(0.5, options.Fps);
    }

    [Fact]
    public void Parse_HelpAndVersion_DoNotRequireInputs()
    {
        Assert.True(CliOptions.Parse(new[] { "--help" }).ShowHelp);
        Assert.True(CliOptions.Parse(new[] { "-h" }).ShowHelp);
        Assert.True(CliOptions.Parse(new[] { "--version" }).ShowVersion);
        Assert.Null(CliOptions.Parse(new[] { "--help" }).ErrorKey);
        Assert.Null(CliOptions.Parse(new[] { "--version" }).ErrorKey);
    }

    [Fact]
    public void Parse_NoArguments_ReportsInputRequired()
    {
        var options = CliOptions.Parse(Array.Empty<string>());
        Assert.Equal("error.input_required", options.ErrorKey);
    }

    [Theory]
    [InlineData("--fps", "0", "error.fps_invalid")]
    [InlineData("--fps", "-1", "error.fps_invalid")]
    [InlineData("--fps", "abc", "error.invalid_number")]
    [InlineData("--width", "-1", "error.width_invalid")]
    [InlineData("--width", "20000", "error.width_invalid")]
    [InlineData("--width", "640", "error.size_invalid")]
    [InlineData("--height", "-1", "error.height_invalid")]
    [InlineData("--height", "360", "error.size_invalid")]
    [InlineData("--quality", "0", "error.quality_invalid")]
    [InlineData("--quality", "101", "error.quality_invalid")]
    [InlineData("--format", "bmp", "error.format_invalid")]
    [InlineData("--mode", "bogus", "error.mode_invalid")]
    public void Parse_InvalidValues_ReportExpectedError(string option, string value, string expectedKey)
    {
        var options = CliOptions.Parse(new[] { "video.mp4", option, value });
        Assert.Equal(expectedKey, options.ErrorKey);
    }

    [Fact]
    public void Parse_ZeroSizeValues_MeanAutomaticSize()
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--width", "0", "--height", "0" });

        Assert.Null(options.ErrorKey);
        Assert.Equal(0, options.Width);
        Assert.Equal(0, options.Height);
    }

    [Fact]
    public void Parse_UnknownOption_ReportsError()
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--nope" });

        Assert.Equal("error.unknown_option", options.ErrorKey);
        Assert.Contains(options.ErrorArgs, arg => arg.Key == "option" && (string?)arg.Value == "--nope");
    }

    [Fact]
    public void Parse_MissingValue_ReportsError()
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--fps" });

        Assert.Equal("error.missing_value", options.ErrorKey);
        Assert.Contains(options.ErrorArgs, arg => arg.Key == "option" && (string?)arg.Value == "--fps");
    }

    [Fact]
    public void Parse_DoubleDash_TreatsRestAsInputs()
    {
        var options = CliOptions.Parse(new[] { "--", "-weird-name.mp4" });

        Assert.Null(options.ErrorKey);
        Assert.Equal(new[] { "-weird-name.mp4" }, options.Inputs);
    }

    [Fact]
    public void Parse_ShortAliases_WorkForCommonOptions()
    {
        var options = CliOptions.Parse(new[]
        {
            "video.mp4", "-o", @"D:\out", "-r", "2", "-m", "auto", "-f", "png", "-s", "640x360", "-q", "80", "-l", "uk"
        });

        Assert.Null(options.ErrorKey);
        Assert.Equal(@"D:\out", options.OutputLocation);
        Assert.Equal(2.0, options.Fps);
        Assert.Equal(FrameRateMode.Auto, options.Mode);
        Assert.Equal(FrameFormat.Png, options.Format);
        Assert.Equal(640, options.Width);
        Assert.Equal(360, options.Height);
        Assert.Equal(80, options.Quality);
        Assert.Equal("uk", options.Language);
        Assert.True(CliOptions.Parse(new[] { "-V" }).ShowVersion);
    }

    [Fact]
    public void Parse_ShortAliasesWithInlineValues_AreSupported()
    {
        var options = CliOptions.Parse(new[]
        {
            "video.mp4", "-o=out", "-r=0.5", "-m=source", "-f=jpeg", "-s=640x360", "-q=85", "-l=uk"
        });

        Assert.Null(options.ErrorKey);
        Assert.Equal("out", options.OutputLocation);
        Assert.Equal(0.5, options.Fps);
        Assert.Equal(FrameRateMode.Source, options.Mode);
        Assert.Equal(FrameFormat.Jpg, options.Format);
        Assert.Equal(640, options.Width);
        Assert.Equal(360, options.Height);
        Assert.Equal(85, options.Quality);
        Assert.Equal("uk", options.Language);
    }

    [Theory]
    [InlineData("1280x720", 1280, 720)]
    [InlineData("1280X720", 1280, 720)]
    [InlineData("1280×720", 1280, 720)]
    [InlineData("1280*720", 1280, 720)]
    [InlineData("1280х720", 1280, 720)]
    [InlineData("0x0", 0, 0)]
    public void Parse_SizeOption_AcceptsSeparators(string value, int width, int height)
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--size", value });

        Assert.Null(options.ErrorKey);
        Assert.Equal(width, options.Width);
        Assert.Equal(height, options.Height);
    }

    [Theory]
    [InlineData("1280")]
    [InlineData("1280x")]
    [InlineData("x720")]
    [InlineData("1280x720x10")]
    [InlineData("abc")]
    [InlineData("1280,720")]
    public void Parse_SizeOption_MalformedValue_ReportsFormatError(string value)
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--size", value });

        Assert.Equal("error.size_format_invalid", options.ErrorKey);
    }

    [Theory]
    [InlineData("20000x720", "error.width_invalid")]
    [InlineData("1280x20000", "error.height_invalid")]
    [InlineData("-1x720", "error.width_invalid")]
    [InlineData("1280x-1", "error.height_invalid")]
    [InlineData("1280x0", "error.size_invalid")]
    [InlineData("0x720", "error.size_invalid")]
    public void Parse_SizeOption_InvalidDimensions_ReportExpectedError(string value, string expectedKey)
    {
        var options = CliOptions.Parse(new[] { "video.mp4", "--size", value });

        Assert.Equal(expectedKey, options.ErrorKey);
    }

    [Fact]
    public void Parse_SizeAndExplicitDimensions_LastValueForEachDimensionWins()
    {
        var first = CliOptions.Parse(new[] { "video.mp4", "--size", "640x360", "--height", "480" });
        Assert.Null(first.ErrorKey);
        Assert.Equal(640, first.Width);
        Assert.Equal(480, first.Height);

        var second = CliOptions.Parse(new[] { "video.mp4", "--height", "480", "--width", "640", "-s", "800x600" });
        Assert.Null(second.ErrorKey);
        Assert.Equal(800, second.Width);
        Assert.Equal(600, second.Height);
    }

    [Fact]
    public void FindLanguageArgument_FindsBothForms()
    {
        Assert.Equal("uk", CliOptions.FindLanguageArgument(new[] { "video.mp4", "--lang", "uk" }));
        Assert.Equal("de", CliOptions.FindLanguageArgument(new[] { "--lang=de", "video.mp4" }));
        Assert.Equal("uk", CliOptions.FindLanguageArgument(new[] { "video.mp4", "-l", "uk" }));
        Assert.Equal("de", CliOptions.FindLanguageArgument(new[] { "-l=de", "video.mp4" }));
        Assert.Null(CliOptions.FindLanguageArgument(new[] { "video.mp4" }));
    }
}
