using System.Diagnostics;
using Usemi.FileConverter.Core.Interfaces;

namespace Usemi.FileConverter.Infrastructure.FileSystem;

public sealed class ExternalLauncher : IExternalLauncher
{
    public void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return;

        if (OperatingSystem.IsWindows())
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        else if (OperatingSystem.IsLinux())
        {
            Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { uri.AbsoluteUri }, UseShellExecute = false });
        }
        else if (OperatingSystem.IsMacOS())
        {
            Process.Start(new ProcessStartInfo("open") { ArgumentList = { uri.AbsoluteUri }, UseShellExecute = false });
        }
    }

    public void OpenFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return;

        if (OperatingSystem.IsWindows())
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
        else if (OperatingSystem.IsLinux())
        {
            Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { filePath }, UseShellExecute = false });
        }
        else if (OperatingSystem.IsMacOS())
        {
            Process.Start(new ProcessStartInfo("open") { ArgumentList = { filePath }, UseShellExecute = false });
        }
    }

    public void OpenFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return;

        var target = Directory.Exists(folderPath)
            ? folderPath
            : Path.GetDirectoryName(folderPath);

        if (string.IsNullOrWhiteSpace(target) || !Directory.Exists(target))
            return;

        if (OperatingSystem.IsWindows())
        {
            if (File.Exists(folderPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe")
                {
                    ArgumentList = { $"/select,\"{folderPath}\"" },
                    UseShellExecute = false
                });
            }
            else
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
        }
        else if (OperatingSystem.IsLinux())
        {
            Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { target }, UseShellExecute = false });
        }
        else if (OperatingSystem.IsMacOS())
        {
            Process.Start(new ProcessStartInfo("open") { ArgumentList = { target }, UseShellExecute = false });
        }
    }
}
