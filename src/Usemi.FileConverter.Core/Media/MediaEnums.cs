namespace Usemi.FileConverter.Core.Media;

public enum MediaType
{
    Unknown = 0,
    Video = 1,
    Audio = 2,
    Image = 3
}

public enum QualityProfile
{
    Fast,
    Balanced,
    HighQuality,
    MaximumQuality,
    SmallFileSize,
    OriginalQuality,
    Custom
}

public enum HardwareEncoderPreference
{
    Auto,
    Cpu,
    Nvenc,
    QuickSync
}

public enum ConversionStatus
{
    Waiting,
    Processing,
    Completed,
    Failed,
    Cancelled
}

public enum DependencySource
{
    None,
    Bundled,
    Managed,
    Custom,
    SystemPath,
    KnownLocation
}

public enum DependencyStatus
{
    NotFound,
    Ready,
    Incompatible,
    Corrupted
}

public enum CollisionPolicy
{
    Rename,
    Skip,
    Overwrite
}

public enum SubtitleMode
{
    Preserve,
    Remove,
    Extract
}
