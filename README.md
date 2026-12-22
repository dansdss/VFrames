# VFrames

VFrames is a portable Windows program that extracts frames from videos using FFmpeg; it expects `ffmpeg.exe` next to the program or in `PATH`.
It comes with two front ends that share the same core.

**Platform and distribution:** portable Windows x64 build distributed as a single folder (no installer or installation).

Version 0.1 supports the **fps** extraction mode only — extracting frames by frame rate, without scene detection or keyframe extraction. The frame rate can be chosen in three ways: a custom fps value, the video's own fps, or an automatic mode that keeps each next unique decoded frame; consecutive duplicate or near-duplicate frames are dropped with FFmpeg's `mpdecimate` filter, without resampling.

Everything the program needs (executables, FFmpeg, language files, settings) lives in a single folder. No installation is required.

## Download and run (release)

1. Open the [latest release](../../releases/latest) page.
2. Download `VFrames-0.1.0-win-x64.zip` (or the archive of the current release).
3. Extract the ZIP. It contains a `VFrames\` folder with `VFrames.exe`, `VFrames-cli.exe`, `ffmpeg.exe`, the `languages\` folder, `LICENSE`, `THIRD-PARTY-NOTICES.txt` and this README.
4. Run `VFrames.exe` from the extracted folder. No installer is required.

Keep the extracted folder together and do not run the programs from inside the ZIP. `settings.json` appears in the program folder at runtime.

## Which front end to use

| Front end | Use it for |
| --- | --- |
| **VFrames.exe** | Working in a window: selecting videos, setting options, watching progress and reading a log. |
| **VFrames-cli.exe** | Scripts, console use and batch jobs; can also prompt interactively when started without arguments. |

## GUI (VFrames.exe)

### Screenshot

<!-- Save a screenshot of the GUI as docs/screenshots/main-window.png, then uncomment the next line. -->
<!-- ![VFrames main window](docs/screenshots/main-window.png) -->

### Quick start

1. Keep the whole `VFrames` folder together.
2. Double-click `VFrames.exe`.
3. Click **Add...** (or drag and drop video files onto the window). Use **Remove** / **Clear** to edit the list.
4. Optionally choose an output location and extraction options.
5. Click **Extract frames**. Watch the progress bar and status line; details are written to the log.
   Use **Cancel** to stop the running extraction.

### Window layout and extraction options

In the GUI the video options are grouped under **Extraction options** in this order: Frame rate mode, Frames per second, Format, Size, Width/Height, JPEG quality. The interface language and theme are in a separate **Interface** group so application settings are not mixed with video settings.

| Option | Default | Meaning |
| --- | --- | --- |
| Frame rate mode | `Custom fps` | Chooses how the output frame rate is determined (see Frame rate modes). |
| Frames per second (fps) | `1` | Sampling rate for Custom fps mode, greater than 0. Fractions such as `0.5` are allowed. Disabled in the other modes. |
| Format | `JPG` | Output image format: `jpg` or `png`. |
| Size | `Auto (W×H)` | `Auto (W×H)` keeps the original size; the dimensions in parentheses show the selected video (or the first video, or `original size` until a video is added). `Custom size` enables the Width and Height fields. |
| Width (px), Height (px) | source size, then `1280`×`720` if no size is known | Used only in `Custom size`; see Output sizing and JPEG quality. |
| JPEG quality (%) | `100` | `1`–`100`, higher is better. Ignored for PNG; see Output sizing and JPEG quality. |
| Language | system, then English | Interface language. |
| Theme | system (Windows theme) | Light or Dark interface theme. The button under **Language** shows the current theme and switches between Light and Dark immediately while no extraction is running. First start and **Reset settings...** choose the Windows app theme. |

When several videos are selected in **Auto** mode, each video keeps its own original size; the dimensions in parentheses follow the highlighted video (or the first one). Width and Height are disabled while Auto is selected.

### Settings

The GUI remembers its options, language, theme, output location and window size in `settings.json` inside the program folder.
The file is created when the window is closed or after an extraction finishes. If it is missing or damaged, defaults are used and a message is written to the log. `settings.example.json` in the repository root shows all default settings and can be copied next to the executables as a starting point; `settings.json` itself is a local runtime file and is not tracked by Git.
The `theme` setting is `system` (follow the Windows app theme), `light` or `dark`; files without a theme use `system`. Older settings files that stored JPEG quality on FFmpeg's 2–31 quantizer scale are converted to percentages automatically when loaded. Older settings that contained only a width are reset to automatic size.
The **Reset settings...** button in the **Interface** group restores all defaults (extraction options, output location, language, theme and window size) after confirmation and saves them immediately. The reset theme is `system`, so the interface follows the Windows app theme again.

## CLI (VFrames-cli.exe)

### Syntax

```
VFrames-cli <video|folder> [<video|folder> ...] [options]
```

### Options

| Option | Description |
| --- | --- |
| `-h`, `--help` | Show help and exit. |
| `-V`, `--version` | Show version and exit. |
| `-o`, `--output <dir>` | Output location where `<video name>_frames` folders are created (default: program folder). |
| `-r`, `--fps <number>` | Frames per second for custom mode, greater than 0 (default: 1). Both `0.5` and `0,5` are accepted. |
| `-m`, `--mode <custom\|source\|auto>` | Frame rate mode: `custom` uses `--fps`, `source` uses the video's own fps, `auto` keeps each next unique decoded frame; consecutive duplicate or near-duplicate frames are dropped with FFmpeg `mpdecimate`, without resampling (default: custom). |
| `-f`, `--format <jpg\|png>` | Output format (default: jpg). `jpeg` is accepted as an alias for `jpg`. |
| `-s`, `--size <WxH>` | Output size in one value, for example `1280x720`; same as setting `--width` and `--height` together. `x`, `X`, `×` or `*` can separate the numbers. |
| `--width <px>` | Output width in pixels for a custom size; must be set together with `--height`. Omit both for the video's original size (default: auto). |
| `--height <px>` | Output height in pixels for a custom size; must be set together with `--width`. Omit both for the video's original size (default: auto). |
| `-q`, `--quality <1-100>` | JPEG quality in percent, higher is better (default: 100). Converted to FFmpeg `-q:v` 2–31. |
| `-l`, `--lang <code>` | Interface language, for example `en` (default: system language, then `en`). |
| `--ffmpeg <path>` | Path to ffmpeg (default: next to the program, then `PATH`). |

Options accept both `--option value` and `--option=value`, and the short aliases accept the same forms (`-q 85` or `-q=85`). Everything after `--` is treated as an input path. Options may be mixed with input paths in any order. If several size options are given, the last value set for each dimension wins.

### Files and folders

Inputs may be video files or folders. A folder contributes the video files directly inside it (top level only), sorted by file name; common video extensions (`.mp4`, `.mov`, `.mkv`, `.avi`, `.webm`, `.m4v`, `.wmv`, `.flv`, `.ts`, `.mpg`, `.mpeg`, `.mts`, `.m2ts`, `.3gp`, `.ogv`) are picked automatically. Duplicate paths are processed once.

### Interactive mode

Run `VFrames-cli.exe` without arguments in an interactive console (for example by double-clicking it) and it asks for a video file or folder; files can also be dragged and dropped into the console window. After the run, press Enter to close the window.

### Output and progress

While extracting, an inline progress bar shows the percent of the current video (based on processed media time), its index in the batch, and the extracted/expected frame count. When output is redirected, progress updates are skipped and only the final lines are printed. Each successful video prints where its frames were saved, followed by a summary with the number of videos, frames and elapsed time.

### Cancelling

FFmpeg runs as a separate process; press Ctrl+C to cancel. Detailed FFmpeg errors are printed to standard error.

### Examples

```
VFrames-cli video.mp4
VFrames-cli clip1.mp4 clip2.mov -r 2 -f png -o D:\frames
VFrames-cli holiday.mp4 -r 0.5 -s 1280x720 -q 85
VFrames-cli D:\videos --mode source
VFrames-cli video.mp4 --mode auto -f png
```

### Exit codes

| Code | Meaning |
| --- | --- |
| `0` | All videos were processed successfully. |
| `1` | Runtime error (missing input, missing FFmpeg, FFmpeg failure) or extraction was cancelled with Ctrl+C. |
| `2` | Invalid command line arguments. |

## Shared behaviour

### Output layout

You choose an **output location**; for every video VFrames creates its own folder inside it:

```
<output location>\<video name>_frames\frame_000001.jpg
<output location>\<video name>_frames\frame_000002.jpg
...
```

- The folder name is the video file name without its extension, sanitized for Windows, plus `_frames`.
- If the output location is blank, the program folder is used.
- Extensions are `.jpg` for JPG and `.png` for PNG. Frame numbers start at 1 and are zero-padded to six digits.

### Frame rate modes

| Mode in GUI | CLI code | Behaviour |
| --- | --- | --- |
| Custom fps | `custom` | Extracts at the fps value chosen by the user. Values higher than the video's own rate are reached by repeating frames. |
| Video's own fps | `source` | The user's fps is ignored. VFrames reads the frame rate reported by the video itself and outputs frames at that rate, without additional resampling. |
| Auto (next unique frame) | `auto` | The user's fps is ignored. Each next distinct decoded frame is kept in order; consecutive duplicate or near-duplicate frames are dropped (FFmpeg `mpdecimate`) and no resampling is done. For example, a file stored at 60 fps whose picture really changes 30 times per second yields about 30 frames per second with no repeated frames. |

In the GUI the fps input is disabled unless **Custom fps** is selected. In the CLI, `--fps` only affects custom mode and is ignored with `--mode source` or `--mode auto`. If the source frame rate cannot be detected in source mode, every decoded frame is extracted.

### Output sizing and JPEG quality

Output size is either automatic (the video's own size) or a custom Width×Height, with each custom dimension from 1 to 16384 pixels. In the GUI, Width and Height are used only in `Custom size`; their starting values are the source size, then `1280`×`720` if no size is known. In the CLI, when `--width` and `--height` are both omitted (or both `0`), every frame keeps its video's original size. Supplying only one of `--width` or `--height` is an error.

When the target aspect ratio differs from the video, the frame is scaled to cover the target and center-cropped to exactly W×H: if the target is narrower than the video, left and right are cropped equally; if it is wider, top and bottom are cropped equally. The result is always exactly Width×Height.

JPEG quality is entered as a percentage from `1` to `100` (default `100`), higher is better. It is converted to FFmpeg `-q:v` (range 2–31, where 2 is best): `100%` → `2`, `50%` → `17`, `1%` → `31`. PNG output ignores the JPEG quality option, and FFmpeg PNG compression defaults are used.

## Localization

English is the base language and is embedded in the program; `resources\languages\en.json` is the English catalog. Ukrainian (`resources\languages\uk.json`), Spanish (`resources\languages\es.json`) and German (`resources\languages\de.json`) are also included. Builds copy the catalogs into the `languages\` folder next to the executables; that runtime `languages\` folder is what the program reads.

- In the GUI, choose the interface language in the **Language** selector; the change applies immediately while no extraction is running.
- In the CLI, use `--lang <code>` (or `-l <code>`), for example `--lang en`, `--lang uk`, `--lang es` or `--lang de`.
- The default is the system language, then English. Missing or empty translations fall back to English.

## Portability and privacy

- VFrames does not require installation and does not write to the registry, `AppData`, or `%TEMP%`.
- When the theme is `system`, VFrames reads the Windows app theme preference (`AppsUseLightTheme` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`); it never changes it.
- The only files it writes are:
  - extracted frames under the chosen output location (or the program folder when no location is given),
  - `settings.json` in the program folder (GUI only).
- The self-contained executables are published without native-library self-extraction, so running them does not unpack anything into `%TEMP%\.net`.
- No network access is performed by VFrames.

## Building from source

Requirements: .NET SDK 10.0.x on Windows x64. FFmpeg is needed at build time to bundle `ffmpeg.exe`.

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -FfmpegPath <path-to-ffmpeg.exe>
```

If `-FfmpegPath` is omitted, `ffmpeg` is located through `PATH`. The script:

1. Publishes `VFrames.exe` (GUI) and `VFrames-cli.exe` (CLI) as self-contained single-file `win-x64` executables from `VFrames.sln`.
2. Assembles a clean portable folder in `publish\VFrames`: both executables, `ffmpeg.exe`, the `languages\` catalogs, `LICENSE`, `THIRD-PARTY-NOTICES.txt` and `README.md`.
3. Validates that all required files exist, that `resources\languages` contains only `en.json`, `uk.json`, `es.json` and `de.json`, and that no local `settings.json` ends up in `publish\VFrames`.
4. Creates `dist\VFrames-<version>-win-x64.zip` (currently `dist\VFrames-0.1.0-win-x64.zip`) with a top-level `VFrames\` folder, ready to attach to a GitHub Release.

To build only the folder and skip the ZIP archive, pass `-NoArchive`:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -NoArchive
```

Run the tests with:

```
dotnet test VFrames.sln -c Release
```

Integration tests create a short synthetic video with FFmpeg and are skipped automatically if no FFmpeg is found. Continuous integration is configured in `.github\workflows\ci.yml`: on every push and pull request a Windows runner runs the tests and verifies the portable build with `build.ps1 -NoArchive`.

### Releasing

The release version comes from `<Version>` in `src\VFrames.Gui\VFrames.Gui.csproj` (the other projects and `CHANGELOG.md` follow the same version). To publish `v0.1.0`:

1. Run the tests and `build.ps1`.
2. Commit the source tree and create the tag: `git tag -a v0.1.0 -m "VFrames v0.1.0"`, then `git push origin main --tags` (adjust the branch name if needed).
3. On GitHub open **Releases → Draft a new release**, select tag `v0.1.0`, and attach `dist\VFrames-0.1.0-win-x64.zip`.
4. In the release notes, link to the repository source for that tag and to the FFmpeg sources listed in `THIRD-PARTY-NOTICES.txt` (GPLv3 requirement).

The ZIP archive belongs only in GitHub Releases: Git repositories should contain source code only, and `VFrames.exe` (about 111 MB) and `ffmpeg.exe` (about 220 MB) exceed GitHub's 100 MB file limit for regular Git history.

### Project layout

Repository (tracked in Git):

```
VFrames\
  .github\
    workflows\
      ci.yml               Windows CI: dotnet test + build.ps1 -NoArchive
  docs\
    screenshots\           place for README screenshots (main-window.png)
  resources\
    VFrames.ico            application icon embedded into the GUI and CLI executables
    languages\
      en.json              base language catalog (also embedded in VFrames.Core)
      uk.json              Ukrainian translation
      es.json              Spanish translation
      de.json              German translation
  src\
    VFrames.Core\          shared core: FFmpeg runner, messages, settings, paths
    VFrames.Gui\           WinForms interface (VFrames.exe)
    VFrames.Cli\           console interface and argument parser (VFrames-cli.exe)
  tests\
    VFrames.Tests\         xUnit tests (unit + FFmpeg integration)
  .gitignore
  build.ps1                portable publish + release ZIP script
  CHANGELOG.md             release notes
  LICENSE                  GNU General Public License v3.0
  README.md
  settings.example.json    template for the optional local settings.json
  THIRD-PARTY-NOTICES.txt  third-party notices (FFmpeg, .NET runtime)
  VFrames.sln
```

Generated by build, test and packaging (ignored by Git, safe to delete):

```
  bin\, obj\               intermediate output in the root and in each project
  publish\
    VFrames\               ready-to-run portable folder
      VFrames.exe
      VFrames-cli.exe
      ffmpeg.exe
      languages\
        en.json  uk.json  es.json  de.json
      LICENSE
      THIRD-PARTY-NOTICES.txt
      README.md
  dist\
    VFrames-0.1.0-win-x64.zip   release archive (contains the VFrames\ folder above)
  settings.json            local runtime settings created by the GUI
```

Language catalogs live in `resources\languages\` in the repository. The Core and test projects link them into the build output as `languages\*.json`, and `build.ps1` copies them into the release folder, so at runtime the program still reads the familiar `languages\` folder next to the executables.

## Known limitations (version 0.1)

- Only the `fps` extraction mode is available (frames are extracted by frame rate, without scene detection or keyframe extraction).
- The fps value is only used in Custom fps mode; Source and Auto determine the frame rate themselves.
- Frame size is either automatic (the video's own size) or a user-entered width and height up to 16384 pixels each; automatic size is shown as `Auto (W×H)` for the highlighted/first video.
- Auto mode drops duplicate frames using FFmpeg's `mpdecimate` filter, so the total frame count is only known when extraction finishes; the status line shows the number of extracted frames without a total. The GUI progress bar follows the processed media time for the current video and restarts from zero for every video.
- PNG output ignores the JPEG quality option, and FFmpeg PNG compression defaults are used. JPEG quality is entered as a percentage and mapped linearly to FFmpeg's 2–31 `-q:v` scale (100% = 2, 1% = 31).
- Existing files with the same frame names are overwritten; extra frames left in the folder from an earlier run with different settings are not deleted.
- FFmpeg must be a full-featured build; VFrames has no built-in decoder.
- Windows only (the self-contained build targets `win-x64`).

## License

Copyright (C) 2026 dansdss

VFrames is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, version 3 of the License (GPL-3.0-only).

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

The full license text is in the `LICENSE` file in the project root.

The distributed package bundles `ffmpeg.exe` from the FFmpeg 9.1 "full build" by gyan.dev, which is also licensed under the GNU General Public License v3; its license text is the same `LICENSE` file in the project root. See `THIRD-PARTY-NOTICES.txt` for author, FFmpeg and .NET runtime notices. The bundled .NET runtime remains under its own MIT license, noted in `THIRD-PARTY-NOTICES.txt`.
