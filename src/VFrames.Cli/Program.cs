// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Diagnostics;
using System.Globalization;
using System.Text;
using VFrames.Core;

namespace VFrames.Cli;

internal static class Program
{
    private const int ProgressBarWidth = 20;

    private static async Task<int> Main(string[] args)
    {
        ConfigureConsoleEncoding();

        // When started without arguments from an interactive console (for example by double-clicking),
        // ask for a video path or folder instead of exiting before the user can read the error.
        var interactive = args.Length == 0 && !Console.IsInputRedirected;
        var requestedLanguage = CliOptions.FindLanguageArgument(args);
        var messages = Messages.Load(requestedLanguage, AppContext.BaseDirectory, warning => Console.Error.WriteLine(warning));

        if (interactive)
        {
            Console.WriteLine(messages.Get("cli.usage"));
            Console.WriteLine(messages.Get("cli.interactive_prompt"));
            var line = Console.ReadLine();
            var entered = CliInputs.SplitInputLine(line);
            if (entered.Count == 0)
                return 0;
            args = entered.ToArray();
        }

        var exitCode = await RunAsync(args, messages);
        if (interactive)
        {
            Console.WriteLine();
            Console.WriteLine(messages.Get("cli.press_enter_to_exit"));
            Console.ReadLine();
        }
        return exitCode;
    }

    private static void ConfigureConsoleEncoding()
    {
        // Use UTF-8 so localized messages and non-ASCII paths are readable both in the console
        // and when output is redirected (for example to a log file).
        try
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            Console.OutputEncoding = utf8;
            Console.InputEncoding = utf8;
        }
        catch (Exception ex) when (ex is IOException or System.Security.SecurityException)
        {
            // Keep the default encoding if the console cannot be reconfigured.
        }
    }

    private static async Task<int> RunAsync(string[] args, Messages messages)
    {
        var options = CliOptions.Parse(args);
        if (options.ShowHelp)
        {
            PrintHelp(messages);
            return 0;
        }

        if (options.ShowVersion)
        {
            Console.WriteLine($"{messages.Get("app.name")} {messages.Get("app.version")}");
            return 0;
        }

        if (options.ErrorKey != null)
        {
            var errorText = messages.Format(options.ErrorKey, options.ErrorArgs);
            Console.Error.WriteLine(messages.Format("cli.usage_error", ("message", errorText)));
            Console.Error.WriteLine(messages.Get("cli.try_help"));
            return 2;
        }

        var resolved = CliInputs.Resolve(options.Inputs);
        if (resolved.ErrorKey != null)
        {
            var errorText = messages.Format(resolved.ErrorKey, resolved.ErrorArgs ?? Array.Empty<(string, object?)>());
            Console.Error.WriteLine(messages.Format("cli.error", ("message", errorText)));
            return 1;
        }

        var ffmpegPath = FfmpegLocator.Find(options.FfmpegPath, AppContext.BaseDirectory);
        if (ffmpegPath == null)
        {
            Console.Error.WriteLine(messages.Format("cli.error", ("message", messages.Get("error.ffmpeg_not_found"))));
            return 1;
        }

        var jobs = resolved.Files
            .Select(input => new ExtractionOptions
            {
                InputPath = input,
                OutputFolder = OutputPaths.ResolveFramesFolder(options.OutputLocation, input, AppContext.BaseDirectory),
                Mode = options.Mode,
                Fps = options.Fps,
                Format = options.Format,
                Width = options.Width,
                Height = options.Height,
                Quality = options.Quality
            })
            .ToList();

        var runner = new FfmpegRunner(ffmpegPath);
        var batch = new BatchRunner(runner);

        using var cts = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelHandler = (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };
        Console.CancelKeyPress += cancelHandler;

        var lastProgressLength = 0;
        var showProgress = !Console.IsOutputRedirected;
        var progress = new InlineProgress(p =>
        {
            if (!showProgress)
                return;

            var line = BuildProgressLine(p, messages);
            var consoleWidth = GetConsoleWidth();
            if (consoleWidth > 10 && line.Length > consoleWidth - 1)
                line = line[..(consoleWidth - 4)] + "...";

            var width = Math.Max(lastProgressLength, line.Length);
            Console.Write("\r" + line.PadRight(width));
            lastProgressLength = line.Length;
        });

        var stopwatch = Stopwatch.StartNew();
        BatchResult result;
        try
        {
            result = await batch.RunAsync(jobs, progress, cts.Token);
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
            stopwatch.Stop();
            if (lastProgressLength > 0 && showProgress)
                Console.Write("\r" + new string(' ', lastProgressLength) + "\r");
        }

        var exitCode = 0;
        var succeeded = 0;
        var failed = 0;
        long totalFrames = 0;
        foreach (var item in result.Items)
        {
            if (item.Cancelled)
                continue;

            var videoName = Path.GetFileName(item.VideoPath);
            if (item.Success)
            {
                succeeded++;
                totalFrames += item.FrameCount;
                Console.WriteLine(messages.Format("cli.done", ("frames", item.FrameCount), ("video", videoName), ("folder", item.OutputFolder)));
                continue;
            }

            failed++;
            exitCode = 1;
            string message;
            if (item.ExitCode < 0)
            {
                message = messages.Format("error.extraction_failed", ("video", videoName), ("message", item.ErrorDetails ?? string.Empty));
            }
            else
            {
                message = messages.Format("error.ffmpeg_failed", ("video", videoName), ("code", item.ExitCode));
                if (!string.IsNullOrWhiteSpace(item.ErrorDetails))
                    message += Environment.NewLine + item.ErrorDetails.Trim();
            }
            Console.Error.WriteLine(messages.Format("cli.error", ("message", message)));
        }

        if (result.Cancelled)
        {
            Console.Error.WriteLine(messages.Get("cli.cancelled"));
            exitCode = 1;
        }
        else if (failed == 0)
        {
            var seconds = stopwatch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
            Console.WriteLine(messages.Format(
                "cli.summary",
                ("videos", succeeded),
                ("frames", totalFrames),
                ("seconds", seconds)));
        }
        else
        {
            Console.WriteLine(messages.Format(
                "cli.summary_errors",
                ("failed", failed),
                ("videos", jobs.Count),
                ("frames", totalFrames)));
        }

        return exitCode;
    }

    private static string BuildProgressLine(BatchProgress progress, Messages messages)
    {
        var videoName = Path.GetFileName(progress.VideoPath);
        var detail = progress.ExpectedFrames is > 0
            ? messages.Format("cli.progress", ("video", videoName), ("frames", progress.FramesExtracted), ("expected", progress.ExpectedFrames.Value))
            : messages.Format("cli.progress_unknown", ("video", videoName), ("frames", progress.FramesExtracted));

        var prefix = progress.VideoCount > 1
            ? string.Create(CultureInfo.InvariantCulture, $"[{progress.VideoIndex + 1}/{progress.VideoCount}] ")
            : string.Empty;

        if (progress.ProgressFraction is double fraction && double.IsFinite(fraction))
        {
            var clamped = Math.Clamp(fraction, 0.0, 1.0);
            var filled = (int)Math.Round(clamped * ProgressBarWidth, MidpointRounding.AwayFromZero);
            var percent = (int)Math.Round(clamped * 100.0, MidpointRounding.AwayFromZero);
            var bar = "[" + new string('#', filled) + new string('-', ProgressBarWidth - filled) + "]";
            return string.Create(CultureInfo.InvariantCulture, $"{prefix}{bar} {percent,3}% {detail}");
        }

        return prefix + detail;
    }

    private static int GetConsoleWidth()
    {
        try
        {
            return Console.WindowWidth;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    private static void PrintHelp(Messages messages)
    {
        Console.WriteLine(messages.Get("cli.usage"));
        Console.WriteLine();
        Console.WriteLine($"{messages.Get("app.name")} — {messages.Get("app.version")}");
        Console.WriteLine(messages.Get("app.description"));
        Console.WriteLine();
        Console.WriteLine(messages.Get("cli.help.inputs"));
        Console.WriteLine(messages.Get("cli.help.interactive"));
        Console.WriteLine();
        WriteOption("-h, --help", messages.Get("cli.help.help"));
        WriteOption("-V, --version", messages.Get("cli.help.version"));
        WriteOption("-o, --output <dir>", messages.Get("cli.help.output"));
        WriteOption("-r, --fps <number>", messages.Get("cli.help.fps"));
        WriteOption("-m, --mode <mode>", messages.Get("cli.help.mode"));
        WriteOption("-f, --format <jpg|png>", messages.Get("cli.help.format"));
        WriteOption("-s, --size <WxH>", messages.Get("cli.help.size"));
        WriteOption("--width <px>", messages.Get("cli.help.width"));
        WriteOption("--height <px>", messages.Get("cli.help.height"));
        WriteOption("-q, --quality <1-100>", messages.Get("cli.help.quality"));
        WriteOption("-l, --lang <code>", messages.Get("cli.help.lang"));
        WriteOption("--ffmpeg <path>", messages.Get("cli.help.ffmpeg"));
        Console.WriteLine();
        Console.WriteLine(messages.Get("cli.help.examples"));
        Console.WriteLine("  VFrames-cli video.mp4");
        Console.WriteLine("  VFrames-cli clip1.mp4 clip2.mov -r 2 -f png -o D:\\frames");
        Console.WriteLine("  VFrames-cli holiday.mp4 -r 0.5 -s 1280x720 -q 85");
        Console.WriteLine("  VFrames-cli D:\\videos --mode source");
        Console.WriteLine("  VFrames-cli video.mp4 --mode auto -f png");
    }

    private static void WriteOption(string option, string description)
    {
        Console.WriteLine($"  {option.PadRight(30)} {description}");
    }

    private sealed class InlineProgress(Action<BatchProgress> handler) : IProgress<BatchProgress>
    {
        public void Report(BatchProgress value) => handler(value);
    }
}
