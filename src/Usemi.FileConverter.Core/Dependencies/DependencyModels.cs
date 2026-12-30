using Usemi.FileConverter.Core.Media;

namespace Usemi.FileConverter.Core.Dependencies;

public sealed class DependencyInfo
{
    public DependencyStatus Status { get; set; } = DependencyStatus.NotFound;
    public DependencySource Source { get; set; } = DependencySource.None;
    public string? FFmpegPath { get; set; }
    public string? FFprobePath { get; set; }
    public string? FFmpegVersion { get; set; }
    public string? FFprobeVersion { get; set; }
    public string? Architecture { get; set; }
    public string? Message { get; set; }
    public HashSet<string> AvailableEncoders { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AvailableDecoders { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsUsable =>
        Status == DependencyStatus.Ready &&
        !string.IsNullOrWhiteSpace(FFmpegPath) &&
        !string.IsNullOrWhiteSpace(FFprobePath);

    public bool SupportsEncoder(string encoderName) =>
        AvailableEncoders.Contains(encoderName);

    public bool SupportsDecoder(string decoderName) =>
        AvailableDecoders.Contains(decoderName);
}

public sealed record HardwareEncoderInfo(
    string Name,
    string Codec,
    string Vendor,
    bool IsHardwareAccelerated,
    bool IsAvailable,
    string Description);

public sealed class HardwareCapabilities
{
    public bool HasNvencH264 { get; set; }
    public bool HasNvencH265 { get; set; }
    public bool HasNvencAv1 { get; set; }
    public bool HasQsvH264 { get; set; }
    public bool HasQsvH265 { get; set; }
    public bool HasQsvAv1 { get; set; }
    public bool HasLibX264 { get; set; }
    public bool HasLibX265 { get; set; }
    public bool HasLibVpxVp9 { get; set; }
    public bool HasLibSvtAv1 { get; set; }
    public bool HasLibAomAv1 { get; set; }
    public List<HardwareEncoderInfo> Encoders { get; set; } = [];
}

public sealed class HistoryRecord
{
    public long Id { get; set; }
    public string SourcePath { get; set; } = string.Empty;
    public string SourceFileName { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public string InputFormat { get; set; } = string.Empty;
    public string OutputFormat { get; set; } = string.Empty;
    public long InputSizeBytes { get; set; }
    public long OutputSizeBytes { get; set; }
    public TimeSpan ConversionDuration { get; set; }
    public DateTimeOffset ConversionDate { get; set; } = DateTimeOffset.UtcNow;
    public ConversionStatus Status { get; set; }
    public string? Encoder { get; set; }
    public string? PresetName { get; set; }
    public string? ErrorMessage { get; set; }
}
