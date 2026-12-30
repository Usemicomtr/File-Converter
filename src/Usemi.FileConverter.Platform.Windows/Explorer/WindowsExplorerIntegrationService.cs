using Microsoft.Win32;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Interfaces;

namespace Usemi.FileConverter.Platform.Windows.Explorer;

/// <summary>
/// Per-user (HKCU) Windows Explorer classic Shell Verb integration.
/// Does not require administrator privileges and never modifies unrelated registry keys.
/// Architected behind IPlatformIntegrationService so a future packaged IExplorerCommand
/// implementation can be added for the modern Windows 11 top-level context menu.
/// </summary>
public sealed class WindowsExplorerIntegrationService : IPlatformIntegrationService
{
    private const string VerbRootKey = @"Software\Classes\*\shell\UsemiFileConverter";
    private const string SubCommandsRootKey = @"Software\Classes\*\shell\UsemiFileConverter\shell";

    public bool IsSupported => OperatingSystem.IsWindows();
    public string PlatformName => "Windows Explorer";

    public bool IsContextMenuRegistered()
    {
        if (!OperatingSystem.IsWindows())
            return false;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(VerbRootKey);
            return key is not null;
        }
        catch
        {
            return false;
        }
    }

    public void RegisterContextMenu(string executablePath)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Windows Explorer integration is only supported on Windows.");

        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        using var root = Registry.CurrentUser.CreateSubKey(VerbRootKey, writable: true);
        root.SetValue("MUIVerb", AppMetadata.ProductName);
        root.SetValue("Icon", $"\"{executablePath}\",0");
        root.SetValue("SubCommands", string.Empty);

        using var openSub = Registry.CurrentUser.CreateSubKey($@"{SubCommandsRootKey}\01_open", writable: true);
        openSub.SetValue(string.Empty, "Open in Usemi File Converter");
        using var openCmd = openSub.CreateSubKey("command", writable: true);
        openCmd.SetValue(string.Empty, $"\"{executablePath}\" \"%1\"");

        using var convertSub = Registry.CurrentUser.CreateSubKey($@"{SubCommandsRootKey}\02_convert_to", writable: true);
        convertSub.SetValue(string.Empty, "Convert to...");
        using var convertCmd = convertSub.CreateSubKey("command", writable: true);
        convertCmd.SetValue(string.Empty, $"\"{executablePath}\" --convert \"%1\"");

        using var lastSub = Registry.CurrentUser.CreateSubKey($@"{SubCommandsRootKey}\03_convert_last", writable: true);
        lastSub.SetValue(string.Empty, "Convert with last settings");
        using var lastCmd = lastSub.CreateSubKey("command", writable: true);
        lastCmd.SetValue(string.Empty, $"\"{executablePath}\" --last \"%1\"");
    }

    public void UnregisterContextMenu()
    {
        if (!OperatingSystem.IsWindows())
            return;

        Registry.CurrentUser.DeleteSubKeyTree(VerbRootKey, throwOnMissingSubKey: false);
    }
}
