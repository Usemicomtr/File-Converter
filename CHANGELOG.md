# Changelog

All notable changes to Usemi File Converter will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-30

### Added
- Multi-project .NET 10 solution (`Core`, `Infrastructure`, `Platform.Windows`, `Platform.Linux`, `CLI`, `App`, and 3 xUnit test projects).
- Avalonia UI + FluentAvalonia desktop GUI with Light, Dark, and System themes.
- NavigationView shell with Convert, Queue, History, Presets, Settings, About, and dedicated **GitHub Source Code** link.
- Real FFmpeg conversion engine (`ProcessStartInfo.ArgumentList`, `-progress pipe:1`, temporary output + atomic replace, safe cancellation).
- Real FFprobe metadata analyzer.
- Intelligent FFmpeg dependency manager (managed, bundled, custom, PATH, known locations) that never modifies existing user FFmpeg installations.
- Hardware encoder detection (`NVENC`, `Intel Quick Sync`, and CPU encoders) with explicit fallback warnings.
- Standalone `usemi-converter` CLI sharing the same conversion engine.
- SQLite conversion history repository (`Microsoft.Data.Sqlite`).
- JSON configuration with corruption recovery and custom JSON presets with import/export.
- Multi-language support: `en-US`, `tr-TR`, `de-DE`, `fr-FR`.
- Windows Explorer per-user Shell Verb context menu integration.
- Linux Dolphin Service Menu and Nautilus script integration.
- Build scripts for Windows (`.exe` / portable ZIP / Inno Setup installer), Linux, `.deb`, and `.rpm`.
- GitHub Actions CI/CD workflows.
