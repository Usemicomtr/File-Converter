namespace Usemi.FileConverter.Core.Media;

public sealed class MediaStreamInfo
{
    public int Index { get; set; }
    public string CodecType { get; set; } = string.Empty;
    public string CodecName { get; set; } = string.Empty;
    public string? CodecLongName { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? PixelFormat { get; set; }
    public string? ColorSpace { get; set; }
    public double? FrameRate { get; set; }
    public int? SampleRate { get; set; }
    public int? Channels { get; set; }
    public string? ChannelLayout { get; set; }
    public long? BitRate { get; set; }
    public string? Language { get; set; }
    public string? Title { get; set; }
}

public sealed class MediaInfo
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName => Path.GetFileName(FilePath);
    public string Extension => Path.GetExtension(FilePath).TrimStart('.').ToLowerInvariant();
    public long FileSizeBytes { get; set; }
    public MediaType MediaType { get; set; } = MediaType.Unknown;
    public string? FormatName { get; set; }
    public string? FormatLongName { get; set; }
    public TimeSpan? Duration { get; set; }
    public long? BitRate { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public double? FrameRate { get; set; }
    public string? VideoCodec { get; set; }
    public string? AudioCodec { get; set; }
    public int? AudioChannels { get; set; }
    public int? SampleRate { get; set; }
    public string? ColorInfo { get; set; }
    public int SubtitleStreamCount { get; set; }
    public bool IsAnimated { get; set; }
    public List<MediaStreamInfo> Streams { get; set; } = [];
    public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string ResolutionDisplay =>
        Width is > 0 && Height is > 0 ? $"{Width}x{Height}" : "-";

    public string DurationDisplay =>
        Duration is { TotalSeconds: > 0 } d
            ? d.TotalHours >= 1 ? d.ToString(@"hh\:mm\:ss") : d.ToString(@"mm\:ss")
            : "-";

    public string FileSizeDisplay => FormatBytes(FileSizeBytes);

    public static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "0 B";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unitIndex = 0;
        while (value >= 1024 && unitIndex < units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{value:0} {units[unitIndex]}" : $"{value:0.##} {units[unitIndex]}";
    }
}
