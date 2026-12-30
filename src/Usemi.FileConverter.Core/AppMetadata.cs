namespace Usemi.FileConverter.Core;

using System.Text.Json;

public static class AppMetadata
{
    public const string ProductName = "Usemi File Converter";
    public const string Publisher = "Usemi";
    public const string Version = "1.0.0";
    public const string BuildNumber = "100";
    public const string ReleaseChannel = "Stable";
    public const string LicenseName = "MIT License";
    public const string DefaultRepositoryUrl = "https://github.com/USEMI_ORGANIZATION/UsemiFileConverter";
    public const string CliExecutableName = "usemi-converter";

    private static readonly Lazy<LinksConfig> LoadedLinks = new(LoadLinks);

    public static string RepositoryUrl => LoadedLinks.Value.SourceCodeLink;
    public static string DocumentationUrl => LoadedLinks.Value.DocsLink;
    public static string IssuesUrl => LoadedLinks.Value.IssuesLink;

    private sealed record LinksConfig(string SourceCodeLink, string DocsLink, string IssuesLink);

    private static LinksConfig LoadLinks()
    {
        // 1. Environment variables (like .env) take highest priority
        var envRepo = Environment.GetEnvironmentVariable("GITHUB_SOURCE_CODE_LINK");
        var envDocs = Environment.GetEnvironmentVariable("GITHUB_DOCS_LINK");
        var envIssues = Environment.GetEnvironmentVariable("GITHUB_ISSUES_LINK");

        string? fileRepo = null, fileDocs = null, fileIssues = null;

        // 2. appsettings.json alongside executable or repository root
        var candidate = FindAppSettingsPath();
        if (candidate is not null)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(candidate));
                var root = doc.RootElement;
                if (root.TryGetProperty("GITHUB_SOURCE_CODE_LINK", out var r) && r.ValueKind == JsonValueKind.String)
                    fileRepo = r.GetString();
                if (root.TryGetProperty("GITHUB_DOCS_LINK", out var d) && d.ValueKind == JsonValueKind.String)
                    fileDocs = d.GetString();
                if (root.TryGetProperty("GITHUB_ISSUES_LINK", out var i) && i.ValueKind == JsonValueKind.String)
                    fileIssues = i.GetString();
            }
            catch
            {
                // Fall back to default URLs if appsettings.json is malformed
            }
        }

        var repo = FirstNonEmpty(envRepo, fileRepo, DefaultRepositoryUrl);
        var docs = FirstNonEmpty(envDocs, fileDocs, $"{repo}#readme");
        var issues = FirstNonEmpty(envIssues, fileIssues, $"{repo}/issues");
        return new LinksConfig(repo, docs, issues);
    }

    private static string? FindAppSettingsPath()
    {
        var besideApp = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(besideApp))
            return besideApp;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && dir is not null; i++, dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "appsettings.json");
            if (File.Exists(path))
                return path;
        }

        return null;
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? DefaultRepositoryUrl;

    public static string GetAppDataDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "Usemi", "FileConverter");
        }

        var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (!string.IsNullOrWhiteSpace(xdgData))
            return Path.Combine(xdgData, "usemi-file-converter");

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".local", "share", "usemi-file-converter");
    }

    public static string GetConfigDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "Usemi", "FileConverter");
        }

        var xdgConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (!string.IsNullOrWhiteSpace(xdgConfig))
            return Path.Combine(xdgConfig, "usemi-file-converter");

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".config", "usemi-file-converter");
    }

    public static string GetManagedDependenciesDirectory() =>
        Path.Combine(GetAppDataDirectory(), "dependencies", "ffmpeg");

    public static string GetLogsDirectory() =>
        Path.Combine(GetAppDataDirectory(), "logs");

    public static string GetDatabasePath() =>
        Path.Combine(GetAppDataDirectory(), "history.db");

    public static string GetPresetsPath() =>
        Path.Combine(GetConfigDirectory(), "presets.json");

    public static string GetConfigPath() =>
        Path.Combine(GetConfigDirectory(), "config.json");
}
