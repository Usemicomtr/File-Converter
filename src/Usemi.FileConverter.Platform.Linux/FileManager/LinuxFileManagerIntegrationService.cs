using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Interfaces;

namespace Usemi.FileConverter.Platform.Linux.FileManager;

/// <summary>
/// XDG-compatible Linux file manager integration (KDE Dolphin Service Menu &amp; Nautilus scripts).
/// </summary>
public sealed class LinuxFileManagerIntegrationService : IPlatformIntegrationService
{
    public bool IsSupported => OperatingSystem.IsLinux();
    public string PlatformName => "Linux File Managers (Dolphin / Nautilus)";

    private static string DolphinMenuPath
    {
        get
        {
            var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var baseDir = !string.IsNullOrWhiteSpace(xdgData)
                ? xdgData
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
            return Path.Combine(baseDir, "kio", "servicemenus", "usemi-file-converter.desktop");
        }
    }

    private static string NautilusScriptPath
    {
        get
        {
            var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var baseDir = !string.IsNullOrWhiteSpace(xdgData)
                ? xdgData
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
            return Path.Combine(baseDir, "nautilus", "scripts", "Convert with Usemi File Converter");
        }
    }

    public bool IsContextMenuRegistered() =>
        OperatingSystem.IsLinux() && (File.Exists(DolphinMenuPath) || File.Exists(NautilusScriptPath));

    public void RegisterContextMenu(string executablePath)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("Linux file manager integration is only supported on Linux.");

        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        // KDE Dolphin service menu
        var dolphinDir = Path.GetDirectoryName(DolphinMenuPath)!;
        Directory.CreateDirectory(dolphinDir);
        var desktopEntry = $"""
            [Desktop Entry]
            Type=Service
            MimeType=video/*;audio/*;image/*;
            Actions=open;convert;

            [Desktop Action open]
            Name=Open in {AppMetadata.ProductName}
            Icon=usemi-file-converter
            Exec="{executablePath}" %F

            [Desktop Action convert]
            Name=Convert with {AppMetadata.ProductName}
            Icon=usemi-file-converter
            Exec="{executablePath}" --convert %F
            """;
        File.WriteAllText(DolphinMenuPath, desktopEntry.Replace("\r\n", "\n"));

        // GNOME Nautilus script
        var nautilusDir = Path.GetDirectoryName(NautilusScriptPath)!;
        Directory.CreateDirectory(nautilusDir);
        var script = $"""
            #!/usr/bin/env bash
            "{executablePath}" "$@" &
            """;
        File.WriteAllText(NautilusScriptPath, script.Replace("\r\n", "\n"));
        try
        {
            File.SetUnixFileMode(NautilusScriptPath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        }
        catch
        {
            // Ignore if filesystem does not support POSIX permissions
        }
    }

    public void UnregisterContextMenu()
    {
        if (!OperatingSystem.IsLinux())
            return;

        if (File.Exists(DolphinMenuPath))
            File.Delete(DolphinMenuPath);
        if (File.Exists(NautilusScriptPath))
            File.Delete(NautilusScriptPath);
    }

    public static string DetectDesktopEnvironment() =>
        Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "unknown";
}
