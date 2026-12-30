namespace Usemi.FileConverter.Core.Media;

public sealed record FormatDefinition(
    string Extension,
    string DisplayName,
    MediaType MediaType,
    string DefaultVideoEncoder,
    string DefaultAudioEncoder,
    string? DefaultImageEncoder = null,
    bool SupportsAnimation = false,
    bool SupportsSubtitles = false,
    bool SupportsMetadata = true);

public static class FormatCatalog
{
    public static readonly IReadOnlyList<FormatDefinition> All =
    [
        // Video
        new("mp4", "MP4 (MPEG-4 Part 14)", MediaType.Video, "libx264", "aac", SupportsSubtitles: true),
        new("mkv", "MKV (Matroska)", MediaType.Video, "libx264", "aac", SupportsSubtitles: true),
        new("mov", "MOV (QuickTime)", MediaType.Video, "libx264", "aac", SupportsSubtitles: true),
        new("avi", "AVI (Audio Video Interleave)", MediaType.Video, "mpeg4", "libmp3lame"),
        new("webm", "WebM", MediaType.Video, "libvpx-vp9", "libopus", SupportsSubtitles: true),
        new("wmv", "WMV (Windows Media Video)", MediaType.Video, "wmv2", "wmav2"),
        new("flv", "FLV (Flash Video)", MediaType.Video, "flv", "aac"),
        new("m4v", "M4V (MPEG-4 Video)", MediaType.Video, "libx264", "aac", SupportsSubtitles: true),
        new("mpeg", "MPEG", MediaType.Video, "mpeg2video", "mp2"),
        new("mpg", "MPG", MediaType.Video, "mpeg2video", "mp2"),
        new("ts", "TS (MPEG Transport Stream)", MediaType.Video, "libx264", "aac"),
        new("3gp", "3GP (3GPP)", MediaType.Video, "libx264", "aac"),

        // Audio
        new("mp3", "MP3 (MPEG Audio Layer III)", MediaType.Audio, "", "libmp3lame"),
        new("wav", "WAV (Waveform Audio)", MediaType.Audio, "", "pcm_s16le"),
        new("flac", "FLAC (Free Lossless Audio)", MediaType.Audio, "", "flac"),
        new("aac", "AAC (Advanced Audio Coding)", MediaType.Audio, "", "aac"),
        new("m4a", "M4A (MPEG-4 Audio)", MediaType.Audio, "", "aac"),
        new("ogg", "OGG (Vorbis)", MediaType.Audio, "", "libvorbis"),
        new("opus", "OPUS", MediaType.Audio, "", "libopus"),
        new("wma", "WMA (Windows Media Audio)", MediaType.Audio, "", "wmav2"),
        new("aiff", "AIFF", MediaType.Audio, "", "pcm_s16be"),

        // Images
        new("png", "PNG", MediaType.Image, "", "", "png"),
        new("jpg", "JPG", MediaType.Image, "", "", "mjpeg"),
        new("jpeg", "JPEG", MediaType.Image, "", "", "mjpeg"),
        new("webp", "WebP", MediaType.Image, "", "", "libwebp", SupportsAnimation: true),
        new("bmp", "BMP", MediaType.Image, "", "", "bmp"),
        new("gif", "GIF", MediaType.Image, "", "", "gif", SupportsAnimation: true),
        new("tiff", "TIFF", MediaType.Image, "", "", "tiff"),
        new("ico", "ICO (Windows Icon)", MediaType.Image, "", "", "png"),
        new("avif", "AVIF", MediaType.Image, "", "", "libaom-av1", SupportsAnimation: true)
    ];

    private static readonly Dictionary<string, FormatDefinition> ByExtension =
        All.ToDictionary(f => f.Extension, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<FormatDefinition> VideoFormats => All.Where(f => f.MediaType == MediaType.Video).ToList();
    public static IReadOnlyList<FormatDefinition> AudioFormats => All.Where(f => f.MediaType == MediaType.Audio).ToList();
    public static IReadOnlyList<FormatDefinition> ImageFormats => All.Where(f => f.MediaType == MediaType.Image).ToList();

    public static string NormalizeExtension(string extension)
    {
        var ext = (extension ?? string.Empty).Trim().TrimStart('.').ToLowerInvariant();
        return ext == "tif" ? "tiff" : ext;
    }

    public static FormatDefinition? GetByExtension(string extensionOrPath)
    {
        if (string.IsNullOrWhiteSpace(extensionOrPath))
            return null;

        var ext = extensionOrPath.Contains('.') && (extensionOrPath.Contains('/') || extensionOrPath.Contains('\\') || extensionOrPath.LastIndexOf('.') > 0)
            ? Path.GetExtension(extensionOrPath)
            : extensionOrPath;

        ext = NormalizeExtension(ext);
        return ByExtension.GetValueOrDefault(ext);
    }

    public static MediaType DetectMediaTypeByExtension(string path) =>
        GetByExtension(path)?.MediaType ?? MediaType.Unknown;

    public static bool IsSupportedExtension(string path) =>
        GetByExtension(path) is not null;

    public static (int? Width, int? Height) ParseResolutionPreset(string? preset)
    {
        if (string.IsNullOrWhiteSpace(preset) || preset.Equals("original", StringComparison.OrdinalIgnoreCase))
            return (null, null);

        return preset.Trim().ToLowerInvariant() switch
        {
            "480p" => (-2, 480),
            "720p" => (-2, 720),
            "1080p" => (-2, 1080),
            "1440p" => (-2, 1440),
            "2160p" or "4k" => (-2, 2160),
            _ => ParseCustomResolution(preset)
        };
    }

    private static (int? Width, int? Height) ParseCustomResolution(string value)
    {
        var parts = value.Split('x', 'X');
        if (parts.Length == 2
            && int.TryParse(parts[0].Trim(), out var w) && w > 0
            && int.TryParse(parts[1].Trim(), out var h) && h > 0)
        {
            return (w, h);
        }

        return (null, null);
    }

    public static double? ParseFpsPreset(string? fps)
    {
        if (string.IsNullOrWhiteSpace(fps) || fps.Equals("original", StringComparison.OrdinalIgnoreCase))
            return null;

        if (double.TryParse(fps.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            && parsed > 0 && parsed <= 240)
        {
            return parsed;
        }

        return null;
    }

    public static QualityProfile ParseQualityProfile(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "fast" => QualityProfile.Fast,
            "balanced" => QualityProfile.Balanced,
            "high" or "highquality" or "high_quality" => QualityProfile.HighQuality,
            "max" or "maximum" or "maximumquality" or "maximum_quality" => QualityProfile.MaximumQuality,
            "small" or "smallfilesize" or "small_file_size" => QualityProfile.SmallFileSize,
            "original" or "originalquality" or "original_quality" => QualityProfile.OriginalQuality,
            "custom" => QualityProfile.Custom,
            _ => QualityProfile.Balanced
        };

    public static HardwareEncoderPreference ParseEncoderPreference(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "cpu" or "software" or "x264" or "x265" => HardwareEncoderPreference.Cpu,
            "nvenc" or "nvidia" => HardwareEncoderPreference.Nvenc,
            "qsv" or "quicksync" or "intel" => HardwareEncoderPreference.QuickSync,
            _ => HardwareEncoderPreference.Auto
        };
}
