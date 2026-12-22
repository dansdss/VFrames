// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Diagnostics;
using VFrames.Core;

namespace VFrames.Tests;

public class FfmpegUnitTests
{
    [Fact]
    public void BuildFilter_UsesInvariantDecimalAndCustomSizeCrop()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Fps = 2.5,
            Width = 1000,
            Height = 500
        };

        Assert.Equal(
            "fps=2.5,scale=1000:500:force_original_aspect_ratio=increase,crop=1000:500",
            FfmpegRunner.BuildFilter(options));
        Assert.Equal("fps=2.5", FfmpegRunner.BuildFilter(options with { Width = 0, Height = 0 }));
    }

    [Fact]
    public void BuildFilter_SourceMode_UsesTheVideoFps()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Mode = FrameRateMode.Source,
            Fps = 1,
            Width = 640,
            Height = 360
        };

        Assert.Equal(
            "fps=29.97,scale=640:360:force_original_aspect_ratio=increase,crop=640:360",
            FfmpegRunner.BuildFilter(options, 29.97));
        Assert.Equal("fps=29.97", FfmpegRunner.BuildFilter(options with { Width = 0, Height = 0 }, 29.97));
        Assert.Equal("scale=640:360:force_original_aspect_ratio=increase,crop=640:360", FfmpegRunner.BuildFilter(options, null));
    }

    [Fact]
    public void BuildFilter_AutoMode_DropsDuplicateFramesWithoutResampling()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Mode = FrameRateMode.Auto,
            Fps = 1,
            Width = 640,
            Height = 360
        };

        Assert.Equal("mpdecimate", FfmpegRunner.BuildFilter(options with { Width = 0, Height = 0 }));
        Assert.Equal(
            "mpdecimate,scale=640:360:force_original_aspect_ratio=increase,crop=640:360",
            FfmpegRunner.BuildFilter(options));
    }

    [Theory]
    [InlineData(100, 2)]
    [InlineData(95, 3)]
    [InlineData(90, 5)]
    [InlineData(50, 17)]
    [InlineData(1, 31)]
    public void JpegQuality_PercentMapsToLowerQuantizer(int percent, int expectedQuantizer)
    {
        Assert.Equal(expectedQuantizer, JpegQuality.ToQuantizer(percent));
    }

    [Theory]
    [InlineData(2, 100)]
    [InlineData(5, 90)]
    [InlineData(31, 1)]
    [InlineData(99, 100)]
    public void JpegQuality_LegacyQuantizerMapsToPercent(int quantizer, int expectedPercent)
    {
        Assert.Equal(expectedPercent, JpegQuality.FromLegacyQuantizer(quantizer));
    }

    [Fact]
    public void BuildArguments_Jpeg_IncludesQualityAndJpgPattern()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Fps = 2,
            Format = FrameFormat.Jpg,
            Quality = 90
        };

        var args = FfmpegRunner.BuildArguments(options);

        Assert.Contains("-progress", args);
        Assert.Contains("pipe:1", args);
        Assert.Contains("-i", args);
        Assert.Contains(options.InputPath, args);
        Assert.Equal("fps=2", args[args.ToList().IndexOf("-vf") + 1]);
        Assert.Equal("passthrough", args[args.ToList().IndexOf("-fps_mode") + 1]);
        Assert.DoesNotContain("-pix_fmt", args);
        Assert.Equal("5", args[args.ToList().IndexOf("-q:v") + 1]);
        Assert.Equal("1", args[args.ToList().IndexOf("-start_number") + 1]);
        Assert.Equal(Path.Combine(@"C:\out\a_frames", "frame_%06d.jpg"), args[^1]);
    }

    [Fact]
    public void BuildArguments_JpegOddCustomSize_Uses444PixelFormatToKeepExactSize()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Fps = 2,
            Format = FrameFormat.Jpg,
            Width = 75,
            Height = 150
        };

        var args = FfmpegRunner.BuildArguments(options);

        Assert.Equal("yuvj444p", args[args.ToList().IndexOf("-pix_fmt") + 1]);
    }

    [Fact]
    public void BuildArguments_SourceMode_IncludesProbedFps()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Mode = FrameRateMode.Source,
            Fps = 1
        };

        var args = FfmpegRunner.BuildArguments(options, 24);

        Assert.Equal("fps=24", args[args.ToList().IndexOf("-vf") + 1]);
        Assert.Equal("passthrough", args[args.ToList().IndexOf("-fps_mode") + 1]);
    }

    [Fact]
    public void BuildArguments_AutoMode_UsesDuplicateRemovalInsteadOfFpsFilter()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Mode = FrameRateMode.Auto,
            Fps = 1
        };

        var args = FfmpegRunner.BuildArguments(options);

        Assert.Equal("mpdecimate", args[args.ToList().IndexOf("-vf") + 1]);
        Assert.DoesNotContain(args, argument => argument.StartsWith("fps=", StringComparison.Ordinal));
        Assert.Equal("passthrough", args[args.ToList().IndexOf("-fps_mode") + 1]);
    }

    [Fact]
    public void GetOutputPattern_EscapesPercentSignsInOutputFolder()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\videos\100% done.mp4",
            OutputFolder = @"C:\out\100% done_frames"
        };

        Assert.Equal(@"C:\out\100%% done_frames\frame_%06d.jpg", FfmpegRunner.GetOutputPattern(options));
        Assert.Equal(
            @"C:\out\a%%b%%c_frames\frame_%06d.png",
            FfmpegRunner.GetOutputPattern(options with { OutputFolder = @"C:\out\a%b%c_frames", Format = FrameFormat.Png }));
    }

    [Fact]
    public void BuildArguments_Png_OmitsQualityAndUsesPngPattern()
    {
        var options = new ExtractionOptions
        {
            InputPath = @"C:\v\a.mp4",
            OutputFolder = @"C:\out\a_frames",
            Fps = 1,
            Format = FrameFormat.Png,
            Quality = 5
        };

        var args = FfmpegRunner.BuildArguments(options);

        Assert.DoesNotContain("-q:v", args);
        Assert.Equal(Path.Combine(@"C:\out\a_frames", "frame_%06d.png"), args[^1]);
    }

    [Fact]
    public void BuildArguments_InvalidValues_Throw()
    {
        var options = new ExtractionOptions { InputPath = "a.mp4", OutputFolder = "out" };

        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Fps = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Width = -1, Height = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Width = 640, Height = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Width = 0, Height = 360 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Width = 20000, Height = 100 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Quality = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => FfmpegRunner.BuildArguments(options with { Quality = 101 }));

        // The user fps is irrelevant outside Custom mode.
        Assert.NotNull(FfmpegRunner.BuildArguments(options with { Mode = FrameRateMode.Source, Fps = 0 }, 24));
        Assert.NotNull(FfmpegRunner.BuildArguments(options with { Mode = FrameRateMode.Auto, Fps = 0 }));
        Assert.NotNull(FfmpegRunner.BuildArguments(options with { Width = 640, Height = 360 }));
    }

    [Fact]
    public void ParseDuration_ParsesFfmpegInputBanner()
    {
        var text = "Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'a.mp4':\n  Duration: 01:02:03.50, start: 0.000000, bitrate: 1234 kb/s";

        Assert.Equal(3723.5, FfmpegRunner.ParseDuration(text));
        Assert.Null(FfmpegRunner.ParseDuration("  Duration: N/A, bitrate: N/A"));
        Assert.Null(FfmpegRunner.ParseDuration("no duration here"));
    }

    [Fact]
    public void ParseFps_ParsesVideoStreamBanner()
    {
        var text = "Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'a.mp4':\n" +
                   "  Stream #0:0[0x1](und): Video: h264 (High), yuv420p, 1920x1080, 5000 kb/s, 29.97 fps, 29.97 tbr, 15360 tbn\n" +
                   "  Stream #0:1[0x2](und): Audio: aac, 48000 Hz, stereo, fltp, 128 kb/s";

        Assert.Equal(29.97, FfmpegRunner.ParseFps(text));
        Assert.Equal(10, FfmpegRunner.ParseFps("Stream #0:0: Video: h264, yuv420p, 160x120, 10 fps, 10 tbr, 10240 tbn"));
        Assert.Null(FfmpegRunner.ParseFps("Duration: 00:00:02.00, bitrate: 100 kb/s"));
        Assert.Null(FfmpegRunner.ParseFps("Stream #0:0: Video: h264, yuv420p, 160x120, 0 fps"));
    }

    [Fact]
    public void ParseDimensions_ParsesVideoStreamBanner()
    {
        var text = "Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'a.mp4':\n" +
                   "  Stream #0:0[0x1](und): Video: h264 (High) (avc1 / 0x31637661), yuv420p(progressive), 1920x1080 [SAR 1:1 DAR 16:9], 5000 kb/s, 29.97 fps\n" +
                   "  Stream #0:1[0x2](und): Audio: aac, 48000 Hz, stereo, fltp, 128 kb/s";

        Assert.Equal((1920, 1080), FfmpegRunner.ParseDimensions(text));
        Assert.Equal((160, 120), FfmpegRunner.ParseDimensions("Stream #0:0: Video: h264, yuv420p, 160x120, 10 fps"));
        Assert.Equal((640, 360), FfmpegRunner.ParseDimensions("Stream #0:0: Video: h264 (avc1 / 0x3163), yuv420p, 640x360, 25 fps"));
        Assert.Null(FfmpegRunner.ParseDimensions("Duration: 00:00:02.00, bitrate: 100 kb/s"));
        Assert.Null(FfmpegRunner.ParseDimensions("Stream #0:0: Video: h264, yuv420p, N/A"));
    }
}

public sealed class FfmpegIntegrationTests : IDisposable
{
    private readonly string _root;
    private readonly string? _ffmpegPath;
    private readonly string? _sample;
    private readonly string? _duplicateSample;

    public FfmpegIntegrationTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "VFrames-it-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _ffmpegPath = FfmpegLocator.Find();
        if (_ffmpegPath != null)
        {
            _sample = Path.Combine(_root, "sample.mp4");
            RunFfmpeg(_ffmpegPath, "-y", "-hide_banner", "-loglevel", "error",
                "-f", "lavfi", "-i", "testsrc=duration=2:size=160x120:rate=10",
                "-pix_fmt", "yuv420p", _sample);

            // 2 seconds of 30 fps content stored at 60 fps, so every frame is repeated.
            _duplicateSample = Path.Combine(_root, "duplicate60.mp4");
            RunFfmpeg(_ffmpegPath, "-y", "-hide_banner", "-loglevel", "error",
                "-f", "lavfi", "-i", "testsrc2=duration=2:size=160x120:rate=30",
                "-vf", "fps=60", "-pix_fmt", "yuv420p", _duplicateSample);
        }
    }

    [Fact]
    public async Task ProbeDuration_ReturnsAboutTwoSeconds()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);

        var duration = await runner.ProbeDurationSecondsAsync(_sample);

        Assert.NotNull(duration);
        Assert.InRange(duration!.Value, 1.9, 2.1);
    }

    [Fact]
    public async Task ProbeVideoInfo_ReturnsDurationFpsAndDimensions()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);

        var info = await runner.ProbeVideoInfoAsync(_sample);

        Assert.NotNull(info.DurationSeconds);
        Assert.InRange(info.DurationSeconds!.Value, 1.9, 2.1);
        Assert.NotNull(info.Fps);
        Assert.InRange(info.Fps!.Value, 9.9, 10.1);
        Assert.Equal(160, info.Width);
        Assert.Equal(120, info.Height);
    }

    [Fact]
    public async Task ExtractAsync_Jpeg_ExtractsFlatNumberedFramesAndReportsProgress()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "jpg_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Fps = 2,
            Format = FrameFormat.Jpg,
            Width = 80,
            Height = 60,
            Quality = 90
        };
        var reports = new List<ExtractionProgress>();

        var result = await runner.ExtractAsync(options, new CollectingProgress(reports.Add), expectedFrames: 4);

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(result.FrameCount, 3, 5);
        var files = Directory.GetFiles(outputFolder, "frame_*.jpg");
        Assert.Equal(result.FrameCount, files.Length);
        Assert.All(files, file => Assert.True(new FileInfo(file).Length > 0));
        Assert.True(File.Exists(Path.Combine(outputFolder, "frame_000001.jpg")));
        var frameInfo = await runner.ProbeVideoInfoAsync(Path.Combine(outputFolder, "frame_000001.jpg"));
        Assert.Equal(80, frameInfo.Width);
        Assert.Equal(60, frameInfo.Height);
        Assert.Empty(Directory.GetDirectories(outputFolder));
        Assert.NotEmpty(reports);
        Assert.All(reports, report => Assert.Equal(4, report.ExpectedFrames));
        Assert.Equal(result.FrameCount, reports[^1].FramesExtracted);
    }

    [Fact]
    public async Task ExtractAsync_ReportsTimeBasedProgressFraction_WhenDurationIsProvided()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var info = await runner.ProbeVideoInfoAsync(_sample);
        var outputFolder = Path.Combine(_root, "duration_progress_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Fps = 4,
            Format = FrameFormat.Jpg,
            Width = 64,
            Height = 48,
            Quality = 80
        };
        var reports = new List<ExtractionProgress>();

        var result = await runner.ExtractAsync(options, new CollectingProgress(reports.Add), durationSeconds: info.DurationSeconds);

        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(reports);
        Assert.All(reports, report => Assert.NotNull(report.ProgressFraction));
        Assert.True(reports[^1].ProgressFraction >= 0.9, $"Last progress fraction was {reports[^1].ProgressFraction}");
        Assert.True(reports[^1].ProgressFraction <= 1.0);
        Assert.Equal(result.FrameCount, reports[^1].FramesExtracted);
    }

    [Fact]
    public async Task ExtractAsync_CustomSizeWithDifferentAspectRatio_CropsToExactDimensions()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);

        foreach (var (width, height, name) in new[] { (100, 100, "square"), (100, 50, "wide"), (75, 150, "tall") })
        {
            var outputFolder = Path.Combine(_root, $"crop_{name}_frames");
            var options = new ExtractionOptions
            {
                InputPath = _sample,
                OutputFolder = outputFolder,
                Fps = 1,
                Format = FrameFormat.Jpg,
                Width = width,
                Height = height
            };

            var result = await runner.ExtractAsync(options);

            Assert.Equal(0, result.ExitCode);
            Assert.InRange(result.FrameCount, 1, 3);
            var frame = Path.Combine(outputFolder, "frame_000001.jpg");
            Assert.True(File.Exists(frame));
            var info = await runner.ProbeVideoInfoAsync(frame);
            Assert.Equal(width, info.Width);
            Assert.Equal(height, info.Height);
        }
    }

    [Fact]
    public async Task ExtractAsync_SourceMode_ExtractsAtTheVideoFps()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "source_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Mode = FrameRateMode.Source,
            Fps = 1 // ignored in Source mode
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(result.FrameCount, 18, 22);
        Assert.Equal(result.FrameCount, Directory.GetFiles(outputFolder, "frame_*.jpg").Length);
    }

    [Fact]
    public async Task ExtractAsync_AutoMode_ExtractsEveryDecodedFrame()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "auto_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Mode = FrameRateMode.Auto,
            Fps = 1 // ignored in Auto mode
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(result.FrameCount, 18, 22);
        Assert.Equal(result.FrameCount, Directory.GetFiles(outputFolder, "frame_*.jpg").Length);
        Assert.True(File.Exists(Path.Combine(outputFolder, "frame_000001.jpg")));
    }

    [Fact]
    public async Task ExtractAsync_AutoMode_SkipsDuplicateFrames()
    {
        if (_ffmpegPath == null || _duplicateSample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "auto_dedup_frames");
        var options = new ExtractionOptions
        {
            InputPath = _duplicateSample,
            OutputFolder = outputFolder,
            Mode = FrameRateMode.Auto,
            Fps = 1 // ignored in Auto mode
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        // 120 stored frames, but only 60 unique ones: duplicates are dropped.
        Assert.InRange(result.FrameCount, 55, 65);
        Assert.Equal(result.FrameCount, Directory.GetFiles(outputFolder, "frame_*.jpg").Length);
    }

    [Fact]
    public async Task ExtractAsync_SourceMode_DoesNotDropDuplicates()
    {
        if (_ffmpegPath == null || _duplicateSample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "source_duplicate_frames");
        var options = new ExtractionOptions
        {
            InputPath = _duplicateSample,
            OutputFolder = outputFolder,
            Mode = FrameRateMode.Source,
            Fps = 1 // ignored in Source mode
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        // Source mode keeps the container's nominal 60 fps: 120 frames for 2 seconds.
        Assert.InRange(result.FrameCount, 115, 125);
        Assert.Equal(result.FrameCount, Directory.GetFiles(outputFolder, "frame_*.jpg").Length);
    }

    [Fact]
    public async Task ExtractAsync_Png_UsesPngExtension()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "png_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Fps = 1,
            Format = FrameFormat.Png
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(result.FrameCount, 1, 3);
        var files = Directory.GetFiles(outputFolder, "frame_*.png");
        Assert.Equal(result.FrameCount, files.Length);
        Assert.Empty(Directory.GetFiles(outputFolder, "frame_*.jpg"));
    }

    [Fact]
    public async Task ExtractAsync_OutputFolderWithPercentSigns_StillWritesNumberedFrames()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var outputFolder = Path.Combine(_root, "100% done_frames");
        var options = new ExtractionOptions
        {
            InputPath = _sample,
            OutputFolder = outputFolder,
            Fps = 2,
            Format = FrameFormat.Jpg
        };

        var result = await runner.ExtractAsync(options);

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(result.FrameCount, 3, 5);
        var files = Directory.GetFiles(outputFolder, "frame_*.jpg");
        Assert.Equal(result.FrameCount, files.Length);
        Assert.True(File.Exists(Path.Combine(outputFolder, "frame_000001.jpg")));
        Assert.False(File.Exists(Path.Combine(outputFolder, "frame_%06d.jpg")));
    }

    [Fact]
    public async Task ExtractAsync_InvalidInput_ReturnsNonZeroExitCodeWithDetails()
    {
        if (_ffmpegPath == null) return;
        var runner = new FfmpegRunner(_ffmpegPath);
        var options = new ExtractionOptions
        {
            InputPath = Path.Combine(_root, "missing.mp4"),
            OutputFolder = Path.Combine(_root, "missing_frames")
        };

        var result = await runner.ExtractAsync(options);

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorDetails));
    }

    [Fact]
    public async Task BatchRunner_ProcessesMultipleVideosIntoPerVideoFolders()
    {
        if (_ffmpegPath == null || _sample == null) return;
        var second = Path.Combine(_root, "second.mp4");
        File.Copy(_sample, second);
        var outputLocation = Path.Combine(_root, "out");
        var jobs = new List<ExtractionOptions>
        {
            new() { InputPath = _sample, OutputFolder = OutputPaths.ResolveFramesFolder(outputLocation, _sample, _root), Fps = 1 },
            new() { InputPath = second, OutputFolder = OutputPaths.ResolveFramesFolder(outputLocation, second, _root), Fps = 1 }
        };
        var progressReports = new List<BatchProgress>();

        var runner = new FfmpegRunner(_ffmpegPath);
        var batch = new BatchRunner(runner);
        var result = await batch.RunAsync(jobs, new CollectingBatchProgress(progressReports.Add));

        Assert.False(result.Cancelled);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, item => Assert.True(item.Success));
        Assert.All(result.Items, item => Assert.True(item.FrameCount >= 1));
        Assert.EndsWith("sample_frames", result.Items[0].OutputFolder);
        Assert.EndsWith("second_frames", result.Items[1].OutputFolder);
        Assert.True(Directory.Exists(result.Items[0].OutputFolder));
        Assert.True(Directory.Exists(result.Items[1].OutputFolder));
        Assert.NotEmpty(progressReports);
        Assert.Contains(progressReports, p => p.VideoIndex == 0);
        Assert.Contains(progressReports, p => p.VideoIndex == 1);
        Assert.Contains(progressReports, p => p.VideoIndex == 0 && p.FramesExtracted == 0);
        Assert.Contains(progressReports, p => p.VideoIndex == 1 && p.FramesExtracted == 0);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort cleanup */ }
    }

    private static void RunFfmpeg(string ffmpegPath, params string[] args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (var argument in args)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start FFmpeg.");
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg exited with code {process.ExitCode}: {stderr}");
    }

    private sealed class CollectingProgress(Action<ExtractionProgress> handler) : IProgress<ExtractionProgress>
    {
        public void Report(ExtractionProgress value) => handler(value);
    }

    private sealed class CollectingBatchProgress(Action<BatchProgress> handler) : IProgress<BatchProgress>
    {
        public void Report(BatchProgress value) => handler(value);
    }
}
