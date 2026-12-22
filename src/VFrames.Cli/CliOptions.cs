// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Globalization;
using VFrames.Core;

namespace VFrames.Cli;

/// <summary>Parsed command line options for VFrames-cli.</summary>
public sealed class CliOptions
{
    public List<string> Inputs { get; } = new();

    public string? OutputLocation { get; set; }

    public double Fps { get; set; } = 1.0;

    public FrameRateMode Mode { get; set; } = FrameRateMode.Custom;

    public FrameFormat Format { get; set; } = FrameFormat.Jpg;

    public int Width { get; set; }

    public int Height { get; set; }

    public int Quality { get; set; } = JpegQuality.DefaultPercent;

    public string? Language { get; set; }

    public string? FfmpegPath { get; set; }

    public bool ShowHelp { get; set; }

    public bool ShowVersion { get; set; }

    /// <summary>Message key of the first validation error, or null when parsing succeeded.</summary>
    public string? ErrorKey { get; private set; }

    public (string Key, object? Value)[] ErrorArgs { get; private set; } = Array.Empty<(string, object?)>();

    private void Fail(string key, params (string Key, object? Value)[] args)
    {
        ErrorKey = key;
        ErrorArgs = args;
    }

    public static CliOptions Parse(IReadOnlyList<string> args)
    {
        var options = new CliOptions();

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (options.ErrorKey != null)
                break;

            if (arg == "--")
            {
                for (var j = i + 1; j < args.Count; j++)
                    options.Inputs.Add(args[j]);
                break;
            }

            var name = arg;
            string? inlineValue = null;
            var equalsIndex = arg.IndexOf('=');
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (equalsIndex > 0)
                {
                    name = arg[..equalsIndex];
                    inlineValue = arg[(equalsIndex + 1)..];
                }
            }
            else if (equalsIndex > 1 && arg.Length > 2 && arg[0] == '-' && arg[1] != '-')
            {
                name = arg[..equalsIndex];
                inlineValue = arg[(equalsIndex + 1)..];
            }

            switch (name)
            {
                case "-h":
                case "--help":
                    options.ShowHelp = true;
                    break;

                case "-V":
                case "--version":
                    options.ShowVersion = true;
                    break;

                case "-o":
                case "--output":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var output))
                        return options;
                    options.OutputLocation = output;
                    break;

                case "-r":
                case "--fps":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var fpsValue))
                        return options;
                    if (!TryParseDouble(fpsValue, out var fps))
                    {
                        options.Fail("error.invalid_number", ("option", name), ("value", fpsValue));
                        return options;
                    }
                    if (fps <= 0)
                    {
                        options.Fail("error.fps_invalid");
                        return options;
                    }
                    options.Fps = fps;
                    break;

                case "-m":
                case "--mode":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var modeValue))
                        return options;
                    if (!FrameRateModes.TryParse(modeValue, out var mode))
                    {
                        options.Fail("error.mode_invalid", ("mode", modeValue));
                        return options;
                    }
                    options.Mode = mode;
                    break;

                case "-f":
                case "--format":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var formatValue))
                        return options;
                    if (!FrameFormats.TryParse(formatValue, out var format))
                    {
                        options.Fail("error.format_invalid", ("format", formatValue));
                        return options;
                    }
                    options.Format = format;
                    break;

                case "-s":
                case "--size":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var sizeValue))
                        return options;
                    if (!TryParseSize(sizeValue, out var sizeWidth, out var sizeHeight))
                    {
                        options.Fail("error.size_format_invalid", ("value", sizeValue));
                        return options;
                    }
                    if (sizeWidth < 0 || sizeWidth > OutputSize.MaxDimension)
                    {
                        options.Fail("error.width_invalid");
                        return options;
                    }
                    if (sizeHeight < 0 || sizeHeight > OutputSize.MaxDimension)
                    {
                        options.Fail("error.height_invalid");
                        return options;
                    }
                    options.Width = sizeWidth;
                    options.Height = sizeHeight;
                    break;

                case "--width":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var widthValue))
                        return options;
                    if (!int.TryParse(widthValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var width))
                    {
                        options.Fail("error.invalid_number", ("option", name), ("value", widthValue));
                        return options;
                    }
                    if (width < 0 || width > OutputSize.MaxDimension)
                    {
                        options.Fail("error.width_invalid");
                        return options;
                    }
                    options.Width = width;
                    break;

                case "--height":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var heightValue))
                        return options;
                    if (!int.TryParse(heightValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
                    {
                        options.Fail("error.invalid_number", ("option", name), ("value", heightValue));
                        return options;
                    }
                    if (height < 0 || height > OutputSize.MaxDimension)
                    {
                        options.Fail("error.height_invalid");
                        return options;
                    }
                    options.Height = height;
                    break;

                case "-q":
                case "--quality":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var qualityValue))
                        return options;
                    if (!int.TryParse(qualityValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quality))
                    {
                        options.Fail("error.invalid_number", ("option", name), ("value", qualityValue));
                        return options;
                    }
                    if (!JpegQuality.IsValidPercent(quality))
                    {
                        options.Fail("error.quality_invalid");
                        return options;
                    }
                    options.Quality = quality;
                    break;

                case "-l":
                case "--lang":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var language))
                        return options;
                    options.Language = language;
                    break;

                case "--ffmpeg":
                    if (!TryTakeValue(args, ref i, name, inlineValue, options, out var ffmpeg))
                        return options;
                    options.FfmpegPath = ffmpeg;
                    break;

                default:
                    if (arg.StartsWith("-", StringComparison.Ordinal) && arg.Length > 1)
                    {
                        options.Fail("error.unknown_option", ("option", name));
                        return options;
                    }
                    options.Inputs.Add(arg);
                    break;
            }
        }

        if (options.ErrorKey == null && !options.ShowHelp && !options.ShowVersion)
        {
            if ((options.Width == 0) != (options.Height == 0))
                options.Fail("error.size_invalid");
            else if (options.Inputs.Count == 0)
                options.Fail("error.input_required");
        }

        return options;
    }

    /// <summary>Finds --lang before full parsing so error messages can be shown in the requested language.</summary>
    public static string? FindLanguageArgument(IReadOnlyList<string> args)
    {
        string? language = null;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "--")
                break;

            if (arg is "--lang" or "-l")
            {
                if (i + 1 < args.Count)
                    language = args[++i];
            }
            else if (arg.StartsWith("--lang=", StringComparison.Ordinal))
            {
                language = arg["--lang=".Length..];
            }
            else if (arg.StartsWith("-l=", StringComparison.Ordinal))
            {
                language = arg["-l=".Length..];
            }
        }
        return language;
    }

    private static bool TryTakeValue(
        IReadOnlyList<string> args,
        ref int index,
        string option,
        string? inlineValue,
        CliOptions options,
        out string value)
    {
        if (inlineValue != null)
        {
            value = inlineValue;
            return true;
        }

        if (index + 1 < args.Count)
        {
            value = args[++index];
            return true;
        }

        value = string.Empty;
        options.Fail("error.missing_value", ("option", option));
        return false;
    }

    private static bool TryParseDouble(string text, out double value)
    {
        var normalized = text.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    /// <summary>Parses a WIDTHxHEIGHT value such as 1280x720 (x, X, ×, or * as separator).</summary>
    private static bool TryParseSize(string text, out int width, out int height)
    {
        width = 0;
        height = 0;

        var trimmed = text.Trim();
        var separators = new[] { 'x', 'X', '×', '*', 'х', 'Х' };
        var separatorIndex = trimmed.IndexOfAny(separators);
        if (separatorIndex <= 0 || separatorIndex >= trimmed.Length - 1)
            return false;
        if (trimmed.IndexOfAny(separators, separatorIndex + 1) >= 0)
            return false;

        var widthText = trimmed[..separatorIndex].Trim();
        var heightText = trimmed[(separatorIndex + 1)..].Trim();
        return int.TryParse(widthText, NumberStyles.Integer, CultureInfo.InvariantCulture, out width)
            && int.TryParse(heightText, NumberStyles.Integer, CultureInfo.InvariantCulture, out height);
    }
}
