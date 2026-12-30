# FFmpeg Dependency Management

## Detection Order

1. Application-managed directory (`%LOCALAPPDATA%\Usemi\FileConverter\dependencies\ffmpeg` on Windows; `$XDG_DATA_HOME/usemi-file-converter/dependencies/ffmpeg` on Linux).
2. Bundled directory alongside the executable (`./ffmpeg/`).
3. User-configured custom `ffmpeg` / `ffprobe` paths.
4. System `PATH`.
5. Known OS installation directories (`WinGet`, `Scoop`, `Chocolatey`, `/usr/bin`, `/usr/local/bin`).

## Safety Guarantees

- Existing user FFmpeg installations are **never** modified, overwritten, updated, or deleted.
- All commands execute via `ProcessStartInfo.ArgumentList` with zero shell execution.
- Binary integrity can be verified using SHA-256 via `IDependencyManager.VerifyFileHashAsync`.
- Licensing (LGPL vs GPL) depends strictly on the FFmpeg build installed on the user's machine.
