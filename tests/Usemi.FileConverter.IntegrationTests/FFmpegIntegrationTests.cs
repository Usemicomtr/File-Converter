using System.Diagnostics;
using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Infrastructure.Configuration;
using Usemi.FileConverter.Infrastructure.FFmpeg;
using Usemi.FileConverter.Infrastructure.FFprobe;
using Xunit;

namespace Usemi.FileConverter.IntegrationTests;

public sealed class FFmpegIntegrationTests
{
    [Fact]
    public async Task AudioConversionAndProbe_EndToEnd_WorksWhenFFmpegInstalled()
    {
        var cfg = new JsonConfigurationService(Path.Combine(Path.GetTempPath(), $"usemi-int-cfg-{Guid.NewGuid():N}.json"));
        var depMgr = new FFmpegDependencyManager(cfg);
        var dep = await depMgr.DetectAsync();
        if (!dep.IsUsable || string.IsNullOrWhiteSpace(dep.FFmpegPath))
            return; // Environment does not have FFmpeg installed

        var tempDir = Path.Combine(Path.GetTempPath(), $"usemi-int-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var wavPath = Path.Combine(tempDir, "tone.wav");
            var mp3Path = Path.Combine(tempDir, "tone.mp3");

            // Generate a tiny 1-second sine wave WAV using FFmpeg lavfi
            using (var gen = new Process())
            {
                gen.StartInfo = new ProcessStartInfo
                {
                    FileName = dep.FFmpegPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    ArgumentList = { "-y", "-f", "lavfi", "-i", "sine=frequency=440:duration=1", wavPath }
                };
                gen.Start();
                await gen.WaitForExitAsync();
                Assert.Equal(0, gen.ExitCode);
            }

            var probe = new FFprobeMediaService(depMgr);
            var sourceInfo = await probe.ProbeAsync(wavPath);
            Assert.Equal(MediaType.Audio, sourceInfo.MediaType);
            Assert.True(sourceInfo.Duration is { TotalSeconds: >= 0.9 });

            var engine = new FFmpegConversionEngine(depMgr);
            var job = new ConversionJob
            {
                InputPath = wavPath,
                OutputPath = mp3Path,
                SourceInfo = sourceInfo,
                Options = new ConversionOptions
                {
                    TargetFormat = "mp3",
                    Quality = QualityProfile.Balanced
                }
            };

            var result = await engine.ConvertAsync(job);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(File.Exists(mp3Path));
            Assert.True(result.OutputSizeBytes > 0);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task LargePngToIcoConversion_EndToEnd_WorksWhenFFmpegInstalled()
    {
        var cfg = new JsonConfigurationService(Path.Combine(Path.GetTempPath(), $"usemi-int-cfg-{Guid.NewGuid():N}.json"));
        var depMgr = new FFmpegDependencyManager(cfg);
        var dep = await depMgr.DetectAsync();
        if (!dep.IsUsable || string.IsNullOrWhiteSpace(dep.FFmpegPath))
            return;

        var tempDir = Path.Combine(Path.GetTempPath(), $"usemi-ico-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var pngPath = Path.Combine(tempDir, "large.png");
            var icoPath = Path.Combine(tempDir, "large.ico");

            using (var gen = new Process())
            {
                gen.StartInfo = new ProcessStartInfo
                {
                    FileName = dep.FFmpegPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    ArgumentList = { "-y", "-f", "lavfi", "-i", "color=c=blue:s=512x512:d=1", "-frames:v", "1", pngPath }
                };
                gen.Start();
                await gen.WaitForExitAsync();
                Assert.Equal(0, gen.ExitCode);
            }

            var engine = new FFmpegConversionEngine(depMgr);
            var job = new ConversionJob
            {
                InputPath = pngPath,
                OutputPath = icoPath,
                Options = new ConversionOptions { TargetFormat = "ico" }
            };

            var result = await engine.ConvertAsync(job);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(File.Exists(icoPath));
            Assert.True(result.OutputSizeBytes > 0);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ConversionEngine_ReportsFailureOnMissingInputFile()
    {
        var cfg = new JsonConfigurationService(Path.Combine(Path.GetTempPath(), $"usemi-int-cfg-{Guid.NewGuid():N}.json"));
        var depMgr = new FFmpegDependencyManager(cfg);
        var engine = new FFmpegConversionEngine(depMgr);

        var job = new ConversionJob
        {
            InputPath = Path.Combine(Path.GetTempPath(), "does-not-exist-usemi.mp4"),
            OutputPath = Path.Combine(Path.GetTempPath(), "out-usemi.mkv"),
            Options = new ConversionOptions { TargetFormat = "mkv" }
        };

        var result = await engine.ConvertAsync(job);
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
    }
}
