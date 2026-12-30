namespace Usemi.FileConverter.Core.Configuration;

public sealed class ApplicationSection
{
    public string Name { get; set; } = AppMetadata.ProductName;
    public string Version { get; set; } = AppMetadata.Version;
    public string Publisher { get; set; } = AppMetadata.Publisher;
    public string Repository { get; set; } = AppMetadata.RepositoryUrl;
}

public sealed class AppearanceSection
{
    public string Theme { get; set; } = "system"; // light, dark, system
    public string Language { get; set; } = "en-US";
    public bool AutoDetectLanguage { get; set; } = true;
    public bool EnableAnimations { get; set; } = true;
}

public sealed class ConversionSection
{
    public string DefaultEncoder { get; set; } = "auto";
    public string DefaultQuality { get; set; } = "balanced";
    public string DefaultResolution { get; set; } = "original";
    public string DefaultOutputFolder { get; set; } = string.Empty;
    public int MaxParallelJobs { get; set; } = 2;
    public bool PreserveMetadata { get; set; } = true;
    public bool ConfirmBeforeOverwrite { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
    public string? TempDirectory { get; set; }
}

public sealed class DependenciesSection
{
    public bool PreferBundled { get; set; } = true;
    public bool AllowSystemFFmpeg { get; set; } = true;
    public bool AllowAutomaticDownload { get; set; } = true;
    public bool VerifyDownloads { get; set; } = true;
    public string? CustomFFmpegPath { get; set; }
    public string? CustomFFprobePath { get; set; }
    public bool CheckUpdatesAutomatically { get; set; }
}

public sealed class IntegrationSection
{
    public bool WindowsExplorerContextMenu { get; set; }
    public bool LinuxDolphinServiceMenu { get; set; }
    public bool LinuxNautilusScript { get; set; }
}

public sealed class AppConfiguration
{
    public ApplicationSection Application { get; set; } = new();
    public AppearanceSection Appearance { get; set; } = new();
    public ConversionSection Conversion { get; set; } = new();
    public DependenciesSection Dependencies { get; set; } = new();
    public IntegrationSection Integration { get; set; } = new();

    public void Normalize()
    {
        Application ??= new();
        Appearance ??= new();
        Conversion ??= new();
        Dependencies ??= new();
        Integration ??= new();

        Application.Name = AppMetadata.ProductName;
        Application.Publisher = AppMetadata.Publisher;
        if (string.IsNullOrWhiteSpace(Application.Repository))
            Application.Repository = AppMetadata.RepositoryUrl;

        var theme = Appearance.Theme?.Trim().ToLowerInvariant();
        Appearance.Theme = theme is "light" or "dark" or "system" ? theme : "system";

        if (string.IsNullOrWhiteSpace(Appearance.Language))
            Appearance.Language = "en-US";

        Conversion.MaxParallelJobs = Math.Clamp(Conversion.MaxParallelJobs, 1, Math.Max(1, Environment.ProcessorCount));
        if (string.IsNullOrWhiteSpace(Conversion.DefaultEncoder))
            Conversion.DefaultEncoder = "auto";
        if (string.IsNullOrWhiteSpace(Conversion.DefaultQuality))
            Conversion.DefaultQuality = "balanced";
        if (string.IsNullOrWhiteSpace(Conversion.DefaultResolution))
            Conversion.DefaultResolution = "original";
    }
}
