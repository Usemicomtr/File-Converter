using Usemi.FileConverter.Core.Media;

namespace Usemi.FileConverter.Core.Conversion;

public sealed class ConversionOptions
{
    public string TargetFormat { get; set; } = "mp4";
    public string? VideoCodec { get; set; }
    public string? AudioCodec { get; set; }
    public string? ResolutionPreset { get; set; } = "original";
    public int? CustomWidth { get; set; }
    public int? CustomHeight { get; set; }
    public string? FpsPreset { get; set; } = "original";
    public double? CustomFps { get; set; }
    public QualityProfile Quality { get; set; } = QualityProfile.Balanced;
    public int? Crf { get; set; }
    public int? VideoBitrateKbps { get; set; }
    public string? EncoderPreset { get; set; }
    public string? PixelFormat { get; set; }
    public int? AudioBitrateKbps { get; set; }
    public int? AudioSampleRate { get; set; }
    public int? AudioChannels { get; set; }
    public int? AudioStreamIndex { get; set; }
    public bool ExtractAudioOnly { get; set; }
    public bool PreserveMetadata { get; set; } = true;
    public bool PreserveAspectRatio { get; set; } = true;
    public bool PreserveAnimation { get; set; } = true;
    public SubtitleMode SubtitleMode { get; set; } = SubtitleMode.Preserve;
    public string? ExternalSubtitlePath { get; set; }
    public int? ImageQuality { get; set; }
    public HardwareEncoderPreference EncoderPreference { get; set; } = HardwareEncoderPreference.Auto;
    public int? Threads { get; set; }
    public string? OutputDirectory { get; set; }
    public string? OutputFileNameTemplate { get; set; }
    public CollisionPolicy CollisionPolicy { get; set; } = CollisionPolicy.Rename;
    public bool UseTemporaryOutputFile { get; set; } = true;
    public string? PresetName { get; set; }

    public ConversionOptions Clone() => (ConversionOptions)MemberwiseClone();
}

public sealed class ConversionJob
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string InputPath { get; init; }
    public required string OutputPath { get; set; }
    public string InputFileName => Path.GetFileName(InputPath);
    public string InputFormat => Path.GetExtension(InputPath).TrimStart('.').ToLowerInvariant();
    public string OutputFormat => Options.TargetFormat.TrimStart('.').ToLowerInvariant();
    public required ConversionOptions Options { get; init; }
    public MediaInfo? SourceInfo { get; set; }
    public ConversionStatus Status { get; set; } = ConversionStatus.Waiting;
    public double ProgressPercent { get; set; }
    public string? Speed { get; set; }
    public TimeSpan? EstimatedRemaining { get; set; }
    public string? ErrorMessage { get; set; }
    public string? UsedEncoder { get; set; }
    public long InputSizeBytes { get; set; }
    public long OutputSizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public TimeSpan? Elapsed => StartedAt is null
        ? null
        : (CompletedAt ?? DateTimeOffset.UtcNow) - StartedAt.Value;
}

public sealed record ConversionProgress(
    Guid JobId,
    double Percent,
    TimeSpan? CurrentTime,
    TimeSpan? TotalDuration,
    string? Speed,
    string? Bitrate,
    TimeSpan? EstimatedRemaining,
    string? StatusMessage = null);

public sealed record ConversionResult(
    bool Success,
    bool Cancelled,
    string OutputPath,
    long InputSizeBytes,
    long OutputSizeBytes,
    TimeSpan Duration,
    string? UsedEncoder,
    string? ErrorMessage = null,
    string? DiagnosticOutput = null,
    int ExitCode = 0);
