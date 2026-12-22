# Changelog

All notable changes to VFrames are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project follows [Semantic Versioning](https://semver.org/).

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
