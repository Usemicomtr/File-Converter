# Architecture

Usemi File Converter is organized into modular .NET 10 projects:

- **`Usemi.FileConverter.Core`** — Domain models, format catalog, presets, configuration schema, path validation, and service interfaces. Zero UI or OS dependencies.
- **`Usemi.FileConverter.Infrastructure`** — Real FFmpeg execution engine, FFprobe JSON analyzer, hardware encoder detector, SQLite history repository, JSON config/preset persistence, external launcher, and JSON localization service.
- **`Usemi.FileConverter.Platform.Windows`** — Per-user (`HKCU`) Windows Explorer Shell Verb context menu integration.
- **`Usemi.FileConverter.Platform.Linux`** — KDE Dolphin Service Menu and GNOME Nautilus script integration using XDG directories.
- **`Usemi.FileConverter.CLI`** — Standalone `usemi-converter` executable sharing `Core` and `Infrastructure`.
- **`Usemi.FileConverter.App`** — Avalonia UI + FluentAvalonia desktop GUI using MVVM (`CommunityToolkit.Mvvm`).
