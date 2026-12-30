using Usemi.FileConverter.Core.Configuration;
using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Dependencies;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Core.Presets;

namespace Usemi.FileConverter.Core.Interfaces;

public interface IMediaProbeService
{
    Task<MediaInfo> ProbeAsync(string filePath, CancellationToken cancellationToken = default);
}

public interface IConversionEngine
{
    Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public interface IDependencyManager
{
    Task<DependencyInfo> DetectAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);
    DependencyInfo? CachedInfo { get; }
    void InvalidateCache();
    string GetManagedDirectory();
    Task<bool> VerifyFileHashAsync(string filePath, string expectedSha256, CancellationToken cancellationToken = default);
}

public interface IHardwareDetector
{
    Task<HardwareCapabilities> DetectAsync(CancellationToken cancellationToken = default);
}

public interface IHistoryRepository
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<long> AddAsync(HistoryRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HistoryRecord>> GetAllAsync(string? search = null, ConversionStatus? statusFilter = null, int limit = 500, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}

public interface IPresetRepository
{
    Task<IReadOnlyList<ConversionPreset>> LoadCustomPresetsAsync(CancellationToken cancellationToken = default);
    Task SaveCustomPresetsAsync(IEnumerable<ConversionPreset> presets, CancellationToken cancellationToken = default);
    Task ExportAsync(string filePath, IEnumerable<ConversionPreset> presets, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConversionPreset>> ImportAsync(string filePath, CancellationToken cancellationToken = default);
}

public interface IConfigurationService
{
    AppConfiguration Current { get; }
    Task<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppConfiguration config, CancellationToken cancellationToken = default);
    Task ExportAsync(string filePath, CancellationToken cancellationToken = default);
    Task<AppConfiguration> ImportAsync(string filePath, CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
}

public interface ILocalizationService
{
    string CurrentLanguage { get; }
    IReadOnlyList<(string Code, string DisplayName)> AvailableLanguages { get; }
    string this[string key] { get; }
    string GetString(string key);
    string Format(string key, params object[] args);
    void SetLanguage(string languageCode);
    event EventHandler? LanguageChanged;
}

public interface IPlatformIntegrationService
{
    bool IsSupported { get; }
    bool IsContextMenuRegistered();
    void RegisterContextMenu(string executablePath);
    void UnregisterContextMenu();
    string PlatformName { get; }
}

public interface IExternalLauncher
{
    void OpenUrl(string url);
    void OpenFile(string filePath);
    void OpenFolder(string folderPath);
}
