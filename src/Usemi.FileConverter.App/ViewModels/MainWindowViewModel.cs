using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Dependencies;
using Usemi.FileConverter.Core.Interfaces;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Core.Presets;
using Usemi.FileConverter.Core.Validation;
using Usemi.FileConverter.Infrastructure.Localization;

namespace Usemi.FileConverter.App.ViewModels;

public sealed partial class QueueItemViewModel : ObservableObject
{
    public ConversionJob Job { get; }
    public CancellationTokenSource Cts { get; set; } = new();

    public QueueItemViewModel(ConversionJob job)
    {
        Job = job;
        _status = job.Status;
        _statusText = job.Status.ToString();
    }

    public string FileName => Job.InputFileName;
    public string InputFormat => Job.InputFormat.ToUpperInvariant();
    public string OutputFormat => Job.OutputFormat.ToUpperInvariant();
    public string OutputPath => Job.OutputPath;

    [ObservableProperty] private ConversionStatus _status;
    [ObservableProperty] private string _statusText;
    [ObservableProperty] private double _progressPercent;
    [ObservableProperty] private string _speedText = "-";
    [ObservableProperty] private string _etaText = "-";
    [ObservableProperty] private string? _errorMessage;

    public bool CanRetry => Status is ConversionStatus.Failed or ConversionStatus.Cancelled;
    public bool IsActive => Status == ConversionStatus.Processing;

    partial void OnStatusChanged(ConversionStatus value)
    {
        Job.Status = value;
        StatusText = value.ToString();
        OnPropertyChanged(nameof(CanRetry));
        OnPropertyChanged(nameof(IsActive));
    }
}

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IConfigurationService _configService;
    private readonly IDependencyManager _dependencyManager;
    private readonly IHardwareDetector _hardwareDetector;
    private readonly IMediaProbeService _probeService;
    private readonly IConversionEngine _conversionEngine;
    private readonly IHistoryRepository _historyRepository;
    private readonly IPresetRepository _presetRepository;
    private readonly IExternalLauncher _launcher;
    private readonly ILocalizationService _loc;
    private readonly IPlatformIntegrationService _platformIntegration;
    private SemaphoreSlim _concurrencyGate = new(2, 2);

    public MainWindowViewModel(
        IConfigurationService configService,
        IDependencyManager dependencyManager,
        IHardwareDetector hardwareDetector,
        IMediaProbeService probeService,
        IConversionEngine conversionEngine,
        IHistoryRepository historyRepository,
        IPresetRepository presetRepository,
        IExternalLauncher launcher,
        ILocalizationService loc,
        IPlatformIntegrationService platformIntegration)
    {
        _configService = configService;
        _dependencyManager = dependencyManager;
        _hardwareDetector = hardwareDetector;
        _probeService = probeService;
        _conversionEngine = conversionEngine;
        _historyRepository = historyRepository;
        _presetRepository = presetRepository;
        _launcher = launcher;
        _loc = loc;
        _platformIntegration = platformIntegration;

        _loc.LanguageChanged += (_, _) => RaiseLocalizationChanged();

        AvailableFormats = new ObservableCollection<string>(FormatCatalog.All.Select(f => f.Extension));
        AvailableQualityProfiles = ["fast", "balanced", "high", "max", "small", "original"];
        AvailableResolutions = ["original", "480p", "720p", "1080p", "1440p", "2160p"];
        AvailableFps = ["original", "24", "30", "60"];
        AvailableEncoders = ["auto", "cpu", "nvenc", "qsv"];
        AvailableThemes = ["system", "light", "dark"];
        AvailableLanguages = new ObservableCollection<string>(_loc.AvailableLanguages.Select(l => l.Code));
    }

    // Localization indexer helper for XAML bindings
    public ILocalizationService Loc => _loc;
    public string this[string key] => _loc.GetString(key);

    public event Action<string>? ThemeTransitionRequested;

    private void RaiseLocalizationChanged()
    {
        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged("Item");
            OnPropertyChanged("Item[]");
            OnPropertyChanged(string.Empty);
        });
    }

    // Navigation
    [ObservableProperty] private string _selectedPage = "convert";
    [ObservableProperty] private string _statusBarMessage = "Ready";

    // Collections
    public ObservableCollection<string> AvailableFormats { get; }
    public ObservableCollection<string> AvailableQualityProfiles { get; }
    public ObservableCollection<string> AvailableResolutions { get; }
    public ObservableCollection<string> AvailableFps { get; }
    public ObservableCollection<string> AvailableEncoders { get; }
    public ObservableCollection<string> AvailableThemes { get; }
    public ObservableCollection<string> AvailableLanguages { get; }

    public ObservableCollection<MediaInfo> SelectedFiles { get; } = [];
    public ObservableCollection<QueueItemViewModel> QueueItems { get; } = [];
    public ObservableCollection<HistoryRecord> HistoryItems { get; } = [];
    public ObservableCollection<ConversionPreset> Presets { get; } = [];
    public ObservableCollection<HardwareEncoderInfo> HardwareEncoders { get; } = [];

    // Convert settings
    [ObservableProperty] private MediaInfo? _activeFileInfo;
    [ObservableProperty] private string _targetFormat = "mp4";
    [ObservableProperty] private string _selectedQuality = "balanced";
    [ObservableProperty] private string _selectedResolution = "original";
    [ObservableProperty] private string _selectedFps = "original";
    [ObservableProperty] private string _selectedEncoder = "auto";
    [ObservableProperty] private string _outputFolder = string.Empty;
    [ObservableProperty] private bool _preserveMetadata = true;
    [ObservableProperty] private bool _extractAudioOnly;
    [ObservableProperty] private bool _isFfmpegReady;
    [ObservableProperty] private string _ffmpegStatusText = "Checking FFmpeg...";

    // History
    [ObservableProperty] private string _historySearch = string.Empty;

    // Presets
    [ObservableProperty] private string _newPresetName = string.Empty;
    [ObservableProperty] private string _newPresetDescription = string.Empty;

    // Settings
    [ObservableProperty] private string _selectedTheme = "system";
    [ObservableProperty] private string _selectedLanguage = "en-US";
    [ObservableProperty] private bool _enableAnimations = true;
    [ObservableProperty] private int _maxParallelJobs = 2;
    [ObservableProperty] private string _customFfmpegPath = string.Empty;
    [ObservableProperty] private string _customFfprobePath = string.Empty;
    [ObservableProperty] private string _dependencySourceText = "-";
    [ObservableProperty] private string _ffmpegVersionText = "-";
    [ObservableProperty] private string _ffprobeVersionText = "-";
    [ObservableProperty] private string _platformIntegrationName = string.Empty;
    [ObservableProperty] private bool _isContextMenuRegistered;
    [ObservableProperty] private bool _isPlatformIntegrationSupported;

    // About
    public string ProductName => AppMetadata.ProductName;
    public string VersionText => $"{AppMetadata.Version} (Build {AppMetadata.BuildNumber} • {AppMetadata.ReleaseChannel})";
    public string PublisherText => AppMetadata.Publisher;
    public string LicenseText => AppMetadata.LicenseName;
    public string RuntimeText => $"{RuntimeInformation.FrameworkDescription} ({RuntimeInformation.OSDescription})";
    public string RepositoryUrl => AppMetadata.RepositoryUrl;

    public async Task InitializeAsync(string[] startupArgs)
    {
        var config = await _configService.LoadAsync();
        SelectedTheme = config.Appearance.Theme;
        SelectedLanguage = config.Appearance.Language;
        EnableAnimations = config.Appearance.EnableAnimations;
        MaxParallelJobs = config.Conversion.MaxParallelJobs;
        SelectedEncoder = config.Conversion.DefaultEncoder;
        SelectedQuality = config.Conversion.DefaultQuality;
        SelectedResolution = config.Conversion.DefaultResolution;
        OutputFolder = config.Conversion.DefaultOutputFolder;
        PreserveMetadata = config.Conversion.PreserveMetadata;
        CustomFfmpegPath = config.Dependencies.CustomFFmpegPath ?? string.Empty;
        CustomFfprobePath = config.Dependencies.CustomFFprobePath ?? string.Empty;

        _concurrencyGate = new SemaphoreSlim(Math.Max(1, MaxParallelJobs), Math.Max(1, MaxParallelJobs));
        App.ApplyTheme(SelectedTheme);

        if (config.Appearance.AutoDetectLanguage && _loc is JsonLocalizationService jloc)
            jloc.ApplySystemLanguage();
        else
            _loc.SetLanguage(SelectedLanguage);
        SelectedLanguage = _loc.CurrentLanguage;

        PlatformIntegrationName = _platformIntegration.PlatformName;
        IsPlatformIntegrationSupported = _platformIntegration.IsSupported;
        IsContextMenuRegistered = _platformIntegration.IsContextMenuRegistered();

        await _historyRepository.InitializeAsync();
        await RefreshPresetsAsync();
        await RefreshDependenciesAsync(forceRefresh: false);
        await RefreshHistoryAsync();

        var fileArgs = startupArgs.Where(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a)).ToList();
        if (fileArgs.Count > 0)
            await AddFilesAsync(fileArgs);
    }

    public async Task AddFilesAsync(IEnumerable<string> paths)
    {
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path)) continue;
            if (SelectedFiles.Any(f => string.Equals(f.FilePath, path, StringComparison.OrdinalIgnoreCase))) continue;

            try
            {
                var info = await _probeService.ProbeAsync(path);
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    SelectedFiles.Add(info);
                    ActiveFileInfo ??= info;
                });
            }
            catch (Exception ex)
            {
                StatusBarMessage = $"Could not inspect {Path.GetFileName(path)}: {ex.Message}";
            }
        }

        StatusBarMessage = $"{SelectedFiles.Count} file(s) ready.";
    }

    public async Task AddFolderAsync(string folderPath, bool recursive = false)
    {
        if (!Directory.Exists(folderPath)) return;
        var opt = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.EnumerateFiles(folderPath, "*", opt)
            .Where(FormatCatalog.IsSupportedExtension)
            .ToList();
        await AddFilesAsync(files);
    }

    [RelayCommand]
    private void ClearSelectedFiles()
    {
        SelectedFiles.Clear();
        ActiveFileInfo = null;
        StatusBarMessage = "Cleared selected files.";
    }

    [RelayCommand]
    private async Task StartConversionAsync()
    {
        if (SelectedFiles.Count == 0)
        {
            StatusBarMessage = _loc.GetString("convert.noFiles");
            return;
        }

        if (!IsFfmpegReady)
        {
            StatusBarMessage = _loc.GetString("convert.ffmpegMissing");
            return;
        }

        var filesToQueue = SelectedFiles.ToList();
        SelectedFiles.Clear();
        ActiveFileInfo = null;
        SelectedPage = "queue";

        foreach (var file in filesToQueue)
        {
            var opts = new ConversionOptions
            {
                TargetFormat = FormatCatalog.NormalizeExtension(TargetFormat),
                Quality = FormatCatalog.ParseQualityProfile(SelectedQuality),
                ResolutionPreset = SelectedResolution,
                FpsPreset = SelectedFps,
                EncoderPreference = FormatCatalog.ParseEncoderPreference(SelectedEncoder),
                OutputDirectory = string.IsNullOrWhiteSpace(OutputFolder) ? null : OutputFolder,
                PreserveMetadata = PreserveMetadata,
                ExtractAudioOnly = ExtractAudioOnly,
                CollisionPolicy = CollisionPolicy.Rename
            };

            var outPath = PathValidator.BuildOutputPath(
                file.FilePath,
                opts.TargetFormat,
                opts.OutputDirectory,
                collisionPolicy: opts.CollisionPolicy);

            var job = new ConversionJob
            {
                InputPath = file.FilePath,
                OutputPath = outPath,
                Options = opts,
                SourceInfo = file,
                InputSizeBytes = file.FileSizeBytes
            };

            var itemVm = new QueueItemViewModel(job);
            QueueItems.Add(itemVm);
            _ = RunJobAsync(itemVm);
        }
    }

    private async Task RunJobAsync(QueueItemViewModel item)
    {
        item.Cts = new CancellationTokenSource();
        var ct = item.Cts.Token;

        await _concurrencyGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                item.Status = ConversionStatus.Processing;
                item.Job.StartedAt = DateTimeOffset.UtcNow;
                item.ProgressPercent = 0;
                item.ErrorMessage = null;
            });

            var progress = new Progress<ConversionProgress>(p =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    item.ProgressPercent = p.Percent;
                    item.SpeedText = p.Speed ?? "-";
                    item.EtaText = p.EstimatedRemaining is { TotalSeconds: > 0 } eta
                        ? eta.ToString(@"mm\:ss")
                        : "-";
                });
            });

            var result = await _conversionEngine.ConvertAsync(item.Job, progress, ct).ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                item.Job.CompletedAt = DateTimeOffset.UtcNow;
                item.Job.OutputSizeBytes = result.OutputSizeBytes;
                item.Job.UsedEncoder = result.UsedEncoder;
                item.Job.ErrorMessage = result.ErrorMessage;

                if (result.Success)
                {
                    item.Status = ConversionStatus.Completed;
                    item.ProgressPercent = 100;
                    item.EtaText = "00:00";
                }
                else if (result.Cancelled)
                {
                    item.Status = ConversionStatus.Cancelled;
                }
                else
                {
                    item.Status = ConversionStatus.Failed;
                    item.ErrorMessage = result.ErrorMessage;
                }
            });

            await _historyRepository.AddAsync(new HistoryRecord
            {
                SourcePath = item.Job.InputPath,
                SourceFileName = item.Job.InputFileName,
                OutputPath = item.Job.OutputPath,
                InputFormat = item.Job.InputFormat,
                OutputFormat = item.Job.OutputFormat,
                InputSizeBytes = result.InputSizeBytes,
                OutputSizeBytes = result.OutputSizeBytes,
                ConversionDuration = result.Duration,
                ConversionDate = DateTimeOffset.UtcNow,
                Status = item.Status,
                Encoder = result.UsedEncoder,
                PresetName = item.Job.Options.PresetName ?? item.Job.Options.Quality.ToString(),
                ErrorMessage = result.ErrorMessage
            });

            await RefreshHistoryAsync();
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.UIThread.InvokeAsync(() => item.Status = ConversionStatus.Cancelled);
        }
        finally
        {
            _concurrencyGate.Release();
        }
    }

    [RelayCommand]
    private void CancelQueueItem(QueueItemViewModel item) => item.Cts.Cancel();

    [RelayCommand]
    private void RetryQueueItem(QueueItemViewModel item)
    {
        if (!item.CanRetry) return;
        item.Status = ConversionStatus.Waiting;
        _ = RunJobAsync(item);
    }

    [RelayCommand]
    private void RemoveQueueItem(QueueItemViewModel item)
    {
        if (item.IsActive) item.Cts.Cancel();
        QueueItems.Remove(item);
    }

    [RelayCommand]
    private void ClearCompletedQueue()
    {
        var done = QueueItems.Where(i => i.Status is ConversionStatus.Completed or ConversionStatus.Cancelled).ToList();
        foreach (var item in done)
            QueueItems.Remove(item);
    }

    [RelayCommand]
    private void CancelAllActive()
    {
        foreach (var item in QueueItems.Where(i => i.IsActive))
            item.Cts.Cancel();
    }

    [RelayCommand]
    public async Task RefreshHistoryAsync()
    {
        var items = await _historyRepository.GetAllAsync(search: HistorySearch);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            HistoryItems.Clear();
            foreach (var r in items)
                HistoryItems.Add(r);
        });
    }

    [RelayCommand]
    private async Task DeleteHistoryRecordAsync(HistoryRecord record)
    {
        await _historyRepository.DeleteAsync(record.Id);
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        await _historyRepository.ClearAsync();
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private void OpenHistoryFile(HistoryRecord record) => _launcher.OpenFile(record.OutputPath);

    [RelayCommand]
    private void OpenHistoryFolder(HistoryRecord record) => _launcher.OpenFolder(record.OutputPath);

    public async Task RefreshPresetsAsync()
    {
        var custom = await _presetRepository.LoadCustomPresetsAsync();
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Presets.Clear();
            foreach (var p in BuiltInPresets.All) Presets.Add(p);
            foreach (var p in custom) Presets.Add(p);
        });
    }

    [RelayCommand]
    private async Task SaveCustomPresetAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPresetName))
            return;

        var preset = new ConversionPreset
        {
            Name = NewPresetName.Trim(),
            Description = NewPresetDescription.Trim(),
            IsBuiltIn = false,
            Options = new ConversionOptions
            {
                TargetFormat = TargetFormat,
                Quality = FormatCatalog.ParseQualityProfile(SelectedQuality),
                ResolutionPreset = SelectedResolution,
                FpsPreset = SelectedFps,
                EncoderPreference = FormatCatalog.ParseEncoderPreference(SelectedEncoder),
                PreserveMetadata = PreserveMetadata,
                PresetName = NewPresetName.Trim()
            }
        };

        Presets.Add(preset);
        await _presetRepository.SaveCustomPresetsAsync(Presets);
        NewPresetName = string.Empty;
        NewPresetDescription = string.Empty;
        StatusBarMessage = $"Saved preset '{preset.Name}'.";
    }

    [RelayCommand]
    private async Task DeletePresetAsync(ConversionPreset preset)
    {
        if (preset.IsBuiltIn) return;
        Presets.Remove(preset);
        await _presetRepository.SaveCustomPresetsAsync(Presets);
    }

    [RelayCommand]
    private void ApplyPreset(ConversionPreset preset)
    {
        if (!string.IsNullOrWhiteSpace(preset.Options.TargetFormat))
            TargetFormat = FormatCatalog.NormalizeExtension(preset.Options.TargetFormat);
        SelectedQuality = preset.Options.Quality switch
        {
            QualityProfile.Fast => "fast",
            QualityProfile.HighQuality => "high",
            QualityProfile.MaximumQuality => "max",
            QualityProfile.SmallFileSize => "small",
            QualityProfile.OriginalQuality => "original",
            _ => "balanced"
        };
        if (!string.IsNullOrWhiteSpace(preset.Options.ResolutionPreset))
            SelectedResolution = preset.Options.ResolutionPreset;
        if (!string.IsNullOrWhiteSpace(preset.Options.FpsPreset))
            SelectedFps = preset.Options.FpsPreset;
        SelectedEncoder = preset.Options.EncoderPreference switch
        {
            HardwareEncoderPreference.Cpu => "cpu",
            HardwareEncoderPreference.Nvenc => "nvenc",
            HardwareEncoderPreference.QuickSync => "qsv",
            _ => "auto"
        };
        PreserveMetadata = preset.Options.PreserveMetadata;
        SelectedPage = "convert";
        StatusBarMessage = $"Applied preset '{preset.Name}'.";
    }

    [RelayCommand]
    public async Task RefreshDependenciesAsync(bool forceRefresh = true)
    {
        var info = await _dependencyManager.DetectAsync(forceRefresh);
        var caps = await _hardwareDetector.DetectAsync();

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsFfmpegReady = info.IsUsable;
            FfmpegStatusText = info.IsUsable
                ? $"FFmpeg Ready ({info.Source})"
                : (info.Message ?? "FFmpeg Not Found");
            DependencySourceText = info.Source.ToString();
            FfmpegVersionText = info.FFmpegVersion ?? "-";
            FfprobeVersionText = info.FFprobeVersion ?? "-";

            HardwareEncoders.Clear();
            foreach (var enc in caps.Encoders)
                HardwareEncoders.Add(enc);
        });
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        var cfg = _configService.Current;
        var previousTheme = cfg.Appearance.Theme;
        cfg.Appearance.Theme = SelectedTheme;
        cfg.Appearance.Language = SelectedLanguage;
        cfg.Appearance.AutoDetectLanguage = false;
        cfg.Appearance.EnableAnimations = EnableAnimations;
        cfg.Conversion.MaxParallelJobs = Math.Clamp(MaxParallelJobs, 1, Math.Max(1, Environment.ProcessorCount));
        cfg.Conversion.DefaultEncoder = SelectedEncoder;
        cfg.Conversion.DefaultQuality = SelectedQuality;
        cfg.Conversion.DefaultResolution = SelectedResolution;
        cfg.Conversion.DefaultOutputFolder = OutputFolder;
        cfg.Conversion.PreserveMetadata = PreserveMetadata;
        cfg.Dependencies.CustomFFmpegPath = string.IsNullOrWhiteSpace(CustomFfmpegPath) ? null : CustomFfmpegPath.Trim();
        cfg.Dependencies.CustomFFprobePath = string.IsNullOrWhiteSpace(CustomFfprobePath) ? null : CustomFfprobePath.Trim();

        await _configService.SaveAsync(cfg);

        var themeChanged = !string.Equals(previousTheme, SelectedTheme, StringComparison.OrdinalIgnoreCase);
        if (themeChanged && EnableAnimations && ThemeTransitionRequested is not null)
            ThemeTransitionRequested.Invoke(SelectedTheme);
        else
            App.ApplyTheme(SelectedTheme);

        _loc.SetLanguage(SelectedLanguage);
        RaiseLocalizationChanged();
        _dependencyManager.InvalidateCache();
        _concurrencyGate = new SemaphoreSlim(cfg.Conversion.MaxParallelJobs, cfg.Conversion.MaxParallelJobs);
        await RefreshDependenciesAsync(forceRefresh: true);
        StatusBarMessage = _loc.GetString("settings.saved");
    }

    [RelayCommand]
    private async Task ResetSettingsAsync()
    {
        await _configService.ResetAsync();
        await InitializeAsync([]);
        StatusBarMessage = "Settings reset to defaults.";
    }

    [RelayCommand]
    private void RegisterContextMenu()
    {
        var exe = Environment.ProcessPath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(exe)) return;
        try
        {
            _platformIntegration.RegisterContextMenu(exe);
            IsContextMenuRegistered = _platformIntegration.IsContextMenuRegistered();
            StatusBarMessage = "Context menu registered.";
        }
        catch (Exception ex)
        {
            StatusBarMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void UnregisterContextMenu()
    {
        try
        {
            _platformIntegration.UnregisterContextMenu();
            IsContextMenuRegistered = _platformIntegration.IsContextMenuRegistered();
            StatusBarMessage = "Context menu removed.";
        }
        catch (Exception ex)
        {
            StatusBarMessage = ex.Message;
        }
    }

    [RelayCommand]
    public void OpenGitHub() => _launcher.OpenUrl(AppMetadata.RepositoryUrl);

    [RelayCommand]
    public void OpenDocumentation() => _launcher.OpenUrl(AppMetadata.DocumentationUrl);
}
