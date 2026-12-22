// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace VFrames.Core;

public sealed record ExtractionProgress(int FramesExtracted, int? ExpectedFrames, double? ProgressFraction = null);

public sealed record ExtractionResult(
    string VideoPath,
    string OutputFolder,
    int FrameCount,
    int ExitCode,
    string ErrorDetails);

/// <summary>Duration, frame rate and frame dimensions read from the video container.</summary>
public sealed record VideoInfo(double? DurationSeconds, double? Fps, int? Width, int? Height);

/// <summary>Runs FFmpeg as a separate process and reports extraction progress.</summary>
public sealed class FfmpegRunner
{
    private static readonly Regex DurationRegex = new(
        @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FpsRegex = new(
        @"(?<![\d.])(\d+(?:\.\d+)?)\s*fps\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex SizeRegex = new(
        @"(\d{1,5})[xX](\d{1,5})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string FfmpegPath { get; }

    public FfmpegRunner(string ffmpegPath)
    {
        if (string.IsNullOrWhiteSpace(ffmpegPath))
            throw new ArgumentException("FFmpeg path is required.", nameof(ffmpegPath));
        FfmpegPath = ffmpegPath;
    }

    /// <summary>
    /// Builds FFmpeg arguments. Source mode uses the supplied source frame rate (or extracts all
    /// frames when it is unknown). Auto mode follows each next distinct decoded frame and drops
    /// consecutive duplicate frames.
    /// </summary>
    public static IReadOnlyList<string> BuildArguments(ExtractionOptions options, double? sourceFps = null)
    {
        if (options.Mode == FrameRateMode.Custom
            && (options.Fps <= 0 || double.IsNaN(options.Fps) || double.IsInfinity(options.Fps)))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "FPS must be greater than 0.");
        }

        if (!OutputSize.IsValid(options.Width, options.Height))
            throw new ArgumentOutOfRangeException(nameof(options), "Set both width and height between 1 and 16384, or leave both 0 for the original size.");
        if (!JpegQuality.IsValidPercent(options.Quality))
            throw new ArgumentOutOfRangeException(nameof(options), "JPEG quality percentage must be between 1 and 100.");

        var arguments = new List<string>
        {
            "-hide_banner",
            "-loglevel", "error",
            "-nostats",
            "-progress", "pipe:1",
            "-y",
            "-i", options.InputPath
        };

        var filter = BuildFilter(options, sourceFps);
        if (!string.IsNullOrEmpty(filter))
        {
            arguments.Add("-vf");
            arguments.Add(filter);
        }

        // Write each produced frame exactly once; the fps filter already performs any resampling.
        arguments.Add("-fps_mode");
        arguments.Add("passthrough");

        if (options.Format == FrameFormat.Jpg)
        {
            // MJPEG with 4:2:0 chroma rounds odd dimensions down; 4:4:4 keeps odd custom sizes exact.
            if (OutputSize.IsValidCustom(options.Width, options.Height)
                && (options.Width % 2 != 0 || options.Height % 2 != 0))
            {
                arguments.Add("-pix_fmt");
                arguments.Add("yuvj444p");
            }

            arguments.Add("-q:v");
            arguments.Add(JpegQuality.ToQuantizer(options.Quality).ToString(CultureInfo.InvariantCulture));
        }

        arguments.Add("-start_number");
        arguments.Add("1");
        arguments.Add(GetOutputPattern(options));
        return arguments;
    }

    /// <summary>
    /// Builds the video filter. Custom mode samples at the user's fps, Source mode samples at the
    /// video's own fps, and Auto mode drops near-duplicate frames without resampling. Width scaling
    /// is appended last.
    /// </summary>
    public static string BuildFilter(ExtractionOptions options, double? sourceFps = null)
    {
        var parts = new List<string>();

        if (options.Mode == FrameRateMode.Custom)
        {
            parts.Add($"fps={FormatFps(options.Fps)}");
        }
        else if (options.Mode == FrameRateMode.Source
                 && sourceFps is > 0
                 && double.IsFinite(sourceFps.Value))
        {
            parts.Add($"fps={FormatFps(sourceFps.Value)}");
        }
        else if (options.Mode == FrameRateMode.Auto)
        {
            // Drops consecutive frames that are visually identical to the last kept frame.
            parts.Add("mpdecimate");
        }

        if (OutputSize.IsValidCustom(options.Width, options.Height))
        {
            var width = options.Width.ToString(CultureInfo.InvariantCulture);
            var height = options.Height.ToString(CultureInfo.InvariantCulture);
            // Scale up/down to cover the target, then crop the overflow symmetrically about the center.
            parts.Add($"scale={width}:{height}:force_original_aspect_ratio=increase");
            parts.Add($"crop={width}:{height}");
        }

        return string.Join(",", parts);
    }

    public static string GetOutputPattern(ExtractionOptions options)
    {
        var extension = FrameFormats.Extension(options.Format);
        // FFmpeg's image2 muxer interprets percent signs in the whole output path as its own
        // pattern syntax; a literal '%' in the output folder (for example a video named
        // "100% done.mp4") must be doubled so the frame numbering pattern still works.
        var folder = options.OutputFolder.Replace("%", "%%", StringComparison.Ordinal);
        return Path.Combine(folder, $"frame_%06d.{extension}");
    }

    /// <summary>Reads duration and frame rate from FFmpeg's input description.</summary>
    public async Task<VideoInfo> ProbeVideoInfoAsync(string inputPath, CancellationToken cancellationToken = default)
    {
        try
        {
            var startInfo = CreateStartInfo();
            startInfo.ArgumentList.Add("-hide_banner");
            startInfo.ArgumentList.Add("-i");
            startInfo.ArgumentList.Add(inputPath);

            using var process = new Process { StartInfo = startInfo };
            if (!process.Start())
                return new VideoInfo(null, null, null, null);

            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            var dimensions = ParseDimensions(stderr);
            int? width = null;
            int? height = null;
            if (dimensions is { } size)
            {
                width = size.Width;
                height = size.Height;
            }
            return new VideoInfo(ParseDuration(stderr), ParseFps(stderr), width, height);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return new VideoInfo(null, null, null, null);
        }
    }

    /// <summary>Reads the video duration from FFmpeg's input description. Returns null if it cannot be parsed.</summary>
    public async Task<double?> ProbeDurationSecondsAsync(string inputPath, CancellationToken cancellationToken = default)
    {
        var info = await ProbeVideoInfoAsync(inputPath, cancellationToken).ConfigureAwait(false);
        return info.DurationSeconds;
    }

    public static double? ParseDuration(string text)
    {
        var match = DurationRegex.Match(text);
        if (!match.Success)
            return null;
        if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hours))
            return null;
        if (!int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes))
            return null;
        if (!double.TryParse(match.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
            return null;
        return hours * 3600 + minutes * 60 + seconds;
    }

    /// <summary>Parses the frame rate from the first video stream in FFmpeg's input banner.</summary>
    public static double? ParseFps(string text)
    {
        foreach (var line in text.Split('\n'))
        {
            if (line.IndexOf("Video:", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var match = FpsRegex.Match(line);
            if (TryParseFps(match, out var fps))
                return fps;
        }

        var fallback = FpsRegex.Match(text);
        return TryParseFps(fallback, out var fallbackFps) ? fallbackFps : null;
    }

    /// <summary>Parses the WxH dimensions from the first video stream in FFmpeg's input banner.</summary>
    public static (int Width, int Height)? ParseDimensions(string text)
    {
        foreach (var line in text.Split('\n'))
        {
            var videoIndex = line.IndexOf("Video:", StringComparison.OrdinalIgnoreCase);
            if (videoIndex < 0)
                continue;

            var details = line[(videoIndex + "Video:".Length)..];
            foreach (Match match in SizeRegex.Matches(details))
            {
                if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var width)
                    || !int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
                {
                    continue;
                }

                if (width > 0 && height > 0 && width <= OutputSize.MaxDimension && height <= OutputSize.MaxDimension)
                    return (width, height);
            }
        }

        return null;
    }

    /// <summary>
    /// Extracts frames into options.OutputFolder. Throws OperationCanceledException when cancelled.
    /// FFmpeg failures are reported through ExtractionResult.ExitCode and ErrorDetails.
    /// </summary>
    public async Task<ExtractionResult> ExtractAsync(
        ExtractionOptions options,
        IProgress<ExtractionProgress>? progress = null,
        int? expectedFrames = null,
        double? sourceFps = null,
        double? durationSeconds = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (options.Mode == FrameRateMode.Source && sourceFps is not > 0)
        {
            var info = await ProbeVideoInfoAsync(options.InputPath, cancellationToken).ConfigureAwait(false);
            sourceFps = info.Fps;
        }

        Directory.CreateDirectory(options.OutputFolder);

        var startInfo = CreateStartInfo();
        foreach (var argument in BuildArguments(options, sourceFps))
            startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo };
        var errorBuffer = new StringBuilder();
        var frameCount = 0;

        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // The process has already exited or could not be killed.
            }
        });

        cancellationToken.ThrowIfCancellationRequested();

        if (!process.Start())
            throw new InvalidOperationException("Failed to start FFmpeg.");

        var stderrTask = Task.Run(async () =>
        {
            string? line;
            while ((line = await process.StandardError.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                lock (errorBuffer)
                {
                    if (errorBuffer.Length > 0)
                        errorBuffer.AppendLine();
                    errorBuffer.Append(line);
                }
            }
        });

        var stdoutTask = Task.Run(async () =>
        {
            string? line;
            int? blockFrames = null;
            long? blockOutTimeUs = null;
            while ((line = await process.StandardOutput.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("frame=", StringComparison.Ordinal))
                {
                    var value = trimmed["frame=".Length..].Trim();
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                        blockFrames = parsed;
                }
                else if (trimmed.StartsWith("out_time_us=", StringComparison.Ordinal))
                {
                    var value = trimmed["out_time_us=".Length..].Trim();
                    if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedUs) && parsedUs >= 0)
                        blockOutTimeUs = parsedUs;
                }
                else if (trimmed.StartsWith("progress=", StringComparison.Ordinal))
                {
                    if (blockFrames is int frames)
                        frameCount = frames;

                    double? fraction = blockOutTimeUs is long outTimeUs
                                       && durationSeconds is > 0
                                       && double.IsFinite(durationSeconds.Value)
                        ? Math.Clamp(outTimeUs / 1_000_000.0 / durationSeconds.Value, 0.0, 1.0)
                        : null;

                    progress?.Report(new ExtractionProgress(frameCount, expectedFrames, fraction));
                    blockFrames = null;
                    blockOutTimeUs = null;
                }
            }
        });

        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
        await Task.WhenAll(stdoutTask, stderrTask).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        string errorDetails;
        lock (errorBuffer)
            errorDetails = errorBuffer.ToString().Trim();

        return new ExtractionResult(options.InputPath, options.OutputFolder, frameCount, process.ExitCode, errorDetails);
    }

    private static string FormatFps(double fps) => fps.ToString("0.############", CultureInfo.InvariantCulture);

    private static bool TryParseFps(Match match, out double fps)
    {
        fps = 0;
        return match.Success
            && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out fps)
            && double.IsFinite(fps)
            && fps > 0
            && fps < 1000;
    }

    private ProcessStartInfo CreateStartInfo()
    {
        return new ProcessStartInfo
        {
            FileName = FfmpegPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
    }
}
