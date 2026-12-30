using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Media;

namespace Usemi.FileConverter.Core.Presets;

public sealed class ConversionPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
    public MediaType? TargetMediaType { get; set; }
    public ConversionOptions Options { get; set; } = new();

    public ConversionPreset Clone(string newName) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Name = newName,
        Description = Description,
        IsBuiltIn = false,
        TargetMediaType = TargetMediaType,
        Options = Options.Clone()
    };
}

public static class BuiltInPresets
{
    public static IReadOnlyList<ConversionPreset> All { get; } =
    [
        new()
        {
            Id = "builtin-fast",
            Name = "Fast",
            Description = "Prioritizes speed with good visual quality.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.Fast,
                Crf = 24,
                EncoderPreset = "veryfast",
                AudioBitrateKbps = 128,
                ImageQuality = 80,
                PresetName = "Fast"
            }
        },
        new()
        {
            Id = "builtin-balanced",
            Name = "Balanced",
            Description = "Recommended balance between file size, speed, and quality.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.Balanced,
                Crf = 21,
                EncoderPreset = "medium",
                AudioBitrateKbps = 192,
                ImageQuality = 85,
                PresetName = "Balanced"
            }
        },
        new()
        {
            Id = "builtin-high",
            Name = "High Quality",
            Description = "Higher visual fidelity with moderate encoding time.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.HighQuality,
                Crf = 18,
                EncoderPreset = "slow",
                AudioBitrateKbps = 256,
                ImageQuality = 92,
                PresetName = "High Quality"
            }
        },
        new()
        {
            Id = "builtin-maximum",
            Name = "Maximum Quality",
            Description = "Near-lossless quality with larger files and slower encoding.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.MaximumQuality,
                Crf = 15,
                EncoderPreset = "veryslow",
                AudioBitrateKbps = 320,
                ImageQuality = 98,
                PresetName = "Maximum Quality"
            }
        },
        new()
        {
            Id = "builtin-small",
            Name = "Small File Size",
            Description = "Compact output for sharing and archiving.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.SmallFileSize,
                Crf = 28,
                EncoderPreset = "slow",
                AudioBitrateKbps = 96,
                ImageQuality = 70,
                PresetName = "Small File Size"
            }
        },
        new()
        {
            Id = "builtin-original",
            Name = "Original Quality",
            Description = "Stream copy or lossless settings wherever supported.",
            IsBuiltIn = true,
            Options = new ConversionOptions
            {
                Quality = QualityProfile.OriginalQuality,
                Crf = 0,
                EncoderPreset = "medium",
                AudioBitrateKbps = 320,
                ImageQuality = 100,
                PresetName = "Original Quality"
            }
        }
    ];
}
