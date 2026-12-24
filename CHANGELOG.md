# Changelog

All notable changes to VFrames are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project follows [Semantic Versioning](https://semver.org/).

## [0.1.1] - 2026-12-24

Git tag: `v0.1.1`.

### Added

- Empty-state hint inside the video list: «Drag videos here or click „Add...“», localized in English, Ukrainian, Spanish and German.
- Coloured log messages in the GUI: successful operations, warnings and errors are visually distinguished in both light and dark themes.
- Square, custom-painted buttons for all window controls, including the accent-coloured «Extract frames» button (green in the light theme, emerald in the dark theme) with consistent hover, pressed and disabled states.
- Per-theme palette presets (`ThemePalette.Light` and `ThemePalette.Dark`) that are swapped as a whole when the theme changes, including consistent native styling of combo boxes, numeric inputs, text fields, lists and the progress bar.

### Changed

- The «JPEG quality (%)» field now sits directly under «Format» in the extraction options.
- Group boxes in the dark theme use a subtle palette-driven border instead of a harsh light outline.
- Placeholders in the output-location hint are localized in Ukrainian, Spanish and German (`<folder>\<video name>_frames\`).
- Disabled width and height values (and other unavailable numeric inputs) use a custom muted text colour instead of the system grey.

### Fixed

- Width and height values (1280 and 720) in the dark theme are now noticeably dimmer when «Auto (original size)» is selected.
- Theme switching no longer leaves native controls or buttons with colours from the previous theme.

## [0.1.0] - 2026-12-21

First public release. Git tag: `v0.1.0`.

### Added

- Portable Windows x64 distribution with two front ends built from the shared `VFrames.Core` library:
  - `VFrames.exe` — WinForms GUI with a video queue, drag and drop, extraction options, progress bar, cancellation and log.
  - `VFrames-cli.exe` — command-line interface for scripts and batch jobs, including interactive mode and documented exit codes.
- Frame extraction through FFmpeg in custom fps, source fps and auto (next unique frame with `mpdecimate`) modes.
- JPG and PNG output, automatic or custom output size, and JPEG quality from 1 to 100 percent.
- Light and dark interface themes, with a theme button under the interface language selector and a system-following default on first start and after reset.
- Interface localization in English, Ukrainian, Spanish and German.
- Portable `build.ps1` that produces the ready-to-run `publish\VFrames` folder and the `dist\VFrames-0.1.0-win-x64.zip` release archive.
- xUnit test suite covering CLI parsing, paths, settings, messages and FFmpeg integration, plus a GitHub Actions CI workflow.
- GNU GPLv3 license text and third-party notices for FFmpeg and the bundled .NET runtime.
