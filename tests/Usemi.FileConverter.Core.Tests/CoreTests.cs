using Usemi.FileConverter.Core.Configuration;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Core.Presets;
using Usemi.FileConverter.Core.Validation;
using Xunit;

namespace Usemi.FileConverter.Core.Tests;

public sealed class CoreTests
{
    [Theory]
    [InlineData("movie.mp4", MediaType.Video)]
    [InlineData("clip.MKV", MediaType.Video)]
    [InlineData("track.flac", MediaType.Audio)]
    [InlineData("voice.opus", MediaType.Audio)]
    [InlineData("photo.webp", MediaType.Image)]
    [InlineData("icon.ico", MediaType.Image)]
    [InlineData("notes.txt", MediaType.Unknown)]
    public void DetectMediaTypeByExtension_Works(string fileName, MediaType expected)
    {
        Assert.Equal(expected, FormatCatalog.DetectMediaTypeByExtension(fileName));
    }

    [Theory]
    [InlineData("1080p", -2, 1080)]
    [InlineData("720p", -2, 720)]
    [InlineData("4k", -2, 2160)]
    [InlineData("1280x720", 1280, 720)]
    [InlineData("original", null, null)]
    public void ParseResolutionPreset_Works(string preset, int? expectedW, int? expectedH)
    {
        var (w, h) = FormatCatalog.ParseResolutionPreset(preset);
        Assert.Equal(expectedW, w);
        Assert.Equal(expectedH, h);
    }

    [Fact]
    public void BuildOutputPath_PreventsOverwritingSameSourceFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"usemi-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var input = Path.Combine(tempDir, "sample.mp4");
            File.WriteAllText(input, "dummy");

            var output = PathValidator.BuildOutputPath(input, "mp4", collisionPolicy: CollisionPolicy.Rename);
            Assert.NotEqual(Path.GetFullPath(input), Path.GetFullPath(output));
            Assert.EndsWith(".mp4", output, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void AppConfiguration_Normalize_ClampsInvalidValues()
    {
        var cfg = new AppConfiguration
        {
            Appearance = new AppearanceSection { Theme = "purple", Language = "" },
            Conversion = new ConversionSection { MaxParallelJobs = 999 }
        };
        cfg.Normalize();

        Assert.Equal("system", cfg.Appearance.Theme);
        Assert.Equal("en-US", cfg.Appearance.Language);
        Assert.InRange(cfg.Conversion.MaxParallelJobs, 1, Math.Max(1, Environment.ProcessorCount));
    }

    [Fact]
    public void BuiltInPresets_ContainsAllStandardProfiles()
    {
        var names = BuiltInPresets.All.Select(p => p.Name).ToList();
        Assert.Contains("Fast", names);
        Assert.Contains("Balanced", names);
        Assert.Contains("High Quality", names);
        Assert.Contains("Maximum Quality", names);
        Assert.Contains("Small File Size", names);
        Assert.Contains("Original Quality", names);
    }
}
