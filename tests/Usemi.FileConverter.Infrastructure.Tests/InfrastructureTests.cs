using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Dependencies;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Core.Presets;
using Usemi.FileConverter.Infrastructure.Configuration;
using Usemi.FileConverter.Infrastructure.Database;
using Usemi.FileConverter.Infrastructure.FFmpeg;
using Usemi.FileConverter.Infrastructure.Localization;
using Xunit;

namespace Usemi.FileConverter.Infrastructure.Tests;

public sealed class InfrastructureTests
{
    [Fact]
    public void ArgumentBuilder_FallsBackWhenHardwareEncoderUnavailable()
    {
        var dep = new DependencyInfo
        {
            Status = DependencyStatus.Ready,
            FFmpegPath = "ffmpeg",
            FFprobePath = "ffprobe",
            AvailableEncoders = ["libx264"]
        };
        var opts = new ConversionOptions
        {
            TargetFormat = "mp4",
            EncoderPreference = HardwareEncoderPreference.Nvenc,
            ResolutionPreset = "1080p",
            PreserveMetadata = false
        };

        var plan = FFmpegArgumentBuilder.Build("in.mov", "out.mp4", opts, dep);
        Assert.Equal("libx264", plan.SelectedEncoder);
        Assert.NotNull(plan.WarningMessage);
        Assert.Contains("-vf", plan.Arguments);
        Assert.Contains("-map_metadata", plan.Arguments);
        Assert.Contains("-1", plan.Arguments);
    }

    [Fact]
    public async Task JsonConfigurationService_RecoversFromCorruptedFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"usemi-cfg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "config.json");
        try
        {
            await File.WriteAllTextAsync(path, "{ broken json !!!");
            var svc = new JsonConfigurationService(path);
            var cfg = await svc.LoadAsync();
            Assert.Equal("system", cfg.Appearance.Theme);
            Assert.NotEmpty(Directory.GetFiles(dir, "*.bak"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task JsonPresetRepository_SaveLoadExportImport_Works()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"usemi-preset-{Guid.NewGuid():N}");
        var path = Path.Combine(dir, "presets.json");
        var exportPath = Path.Combine(dir, "exported.json");
        try
        {
            var repo = new JsonPresetRepository(path);
            var custom = new ConversionPreset
            {
                Name = "My WebM",
                Description = "Compact VP9",
                Options = new ConversionOptions { TargetFormat = "webm", Quality = QualityProfile.SmallFileSize }
            };
            await repo.SaveCustomPresetsAsync([custom]);
            var loaded = await repo.LoadCustomPresetsAsync();
            Assert.Single(loaded);
            Assert.Equal("My WebM", loaded[0].Name);

            await repo.ExportAsync(exportPath, loaded);
            var imported = await repo.ImportAsync(exportPath);
            Assert.Single(imported);
            Assert.Equal("My WebM", imported[0].Name);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task SqliteHistoryRepository_CrudAndSearch_Works()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"usemi-db-{Guid.NewGuid():N}");
        var dbPath = Path.Combine(dir, "history.db");
        try
        {
            var repo = new SqliteHistoryRepository(dbPath);
            await repo.InitializeAsync();
            var id = await repo.AddAsync(new HistoryRecord
            {
                SourcePath = "/tmp/demo.mp4",
                SourceFileName = "demo.mp4",
                OutputPath = "/tmp/demo.mkv",
                InputFormat = "mp4",
                OutputFormat = "mkv",
                InputSizeBytes = 1024,
                OutputSizeBytes = 512,
                ConversionDuration = TimeSpan.FromSeconds(2),
                Status = ConversionStatus.Completed,
                Encoder = "libx264",
                PresetName = "Balanced"
            });

            Assert.True(id > 0);
            var found = await repo.GetAllAsync(search: "demo");
            Assert.Single(found);

            await repo.DeleteAsync(id);
            var afterDelete = await repo.GetAllAsync();
            Assert.Empty(afterDelete);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void LocalizationService_SwitchesLanguageAndFallsBackToEnglish()
    {
        var loc = new JsonLocalizationService();
        loc.SetLanguage("tr-TR");
        Assert.Equal("Dönüştür", loc.GetString("nav.convert"));
        loc.SetLanguage("en-US");
        Assert.Equal("Convert", loc.GetString("nav.convert"));
        Assert.Equal("non.existent.key", loc.GetString("non.existent.key"));
    }
}
