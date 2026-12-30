using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Conversion;
using Usemi.FileConverter.Core.Interfaces;
using Usemi.FileConverter.Core.Media;
using Usemi.FileConverter.Core.Presets;
using Usemi.FileConverter.Core.Validation;
using Usemi.FileConverter.Infrastructure.Configuration;
using Usemi.FileConverter.Infrastructure.Database;
using Usemi.FileConverter.Infrastructure.FFmpeg;
using Usemi.FileConverter.Infrastructure.FFprobe;

namespace Usemi.FileConverter.CLI;

public static class Program
{
    private static readonly JsonSerializerOptions JsonOutOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static async Task<int> Main(string[] args)
    {
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<IConfigurationService, JsonConfigurationService>();
        services.AddSingleton<IDependencyManager, FFmpegDependencyManager>();
        services.AddSingleton<IHardwareDetector, HardwareDetector>();
        services.AddSingleton<IMediaProbeService, FFprobeMediaService>();
        services.AddSingleton<IConversionEngine, FFmpegConversionEngine>();
        services.AddSingleton<IHistoryRepository, SqliteHistoryRepository>();
        services.AddSingleton<IPresetRepository, JsonPresetRepository>();

        await using var provider = services.BuildServiceProvider();
        var configService = provider.GetRequiredService<IConfigurationService>();
        await configService.LoadAsync(cts.Token);

        if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
        {
            PrintHelp();
            return 0;
        }

        if (args[0] is "--version" or "-v" or "version")
        {
            Console.WriteLine($"{AppMetadata.CliExecutableName} {AppMetadata.Version} ({AppMetadata.ProductName})");
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        var parsed = ParseArgs(args.Skip(1).ToArray());

        try
        {
            return command switch
            {
                "formats" => HandleFormats(parsed),
                "hardware" => await HandleHardwareAsync(provider, parsed, cts.Token),
                "dependencies" => await HandleDependenciesAsync(provider, parsed, cts.Token),
                "info" => await HandleInfoAsync(provider, parsed, cts.Token),
                "convert" => await HandleConvertAsync(provider, parsed, cts.Token),
                "batch" => await HandleBatchAsync(provider, parsed, cts.Token),
                _ => UnknownCommand(command)
            };
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Operation cancelled.");
            return 130;
        }
        catch (Exception ex)
        {
            if (parsed.HasFlag("json"))
                Console.WriteLine(JsonSerializer.Serialize(new { success = false, error = ex.Message }, JsonOutOptions));
            else
                Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int HandleFormats(ParsedArgs parsed)
    {
        if (parsed.HasFlag("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(FormatCatalog.All, JsonOutOptions));
            return 0;
        }

        PrintFormatGroup("Video", FormatCatalog.VideoFormats);
        PrintFormatGroup("Audio", FormatCatalog.AudioFormats);
        PrintFormatGroup("Image", FormatCatalog.ImageFormats);
        return 0;
    }

    private static void PrintFormatGroup(string title, IReadOnlyList<FormatDefinition> formats)
    {
        Console.WriteLine($"\n{title}:");
        foreach (var f in formats)
            Console.WriteLine($"  .{f.Extension,-6} {f.DisplayName}");
    }

    private static async Task<int> HandleHardwareAsync(IServiceProvider provider, ParsedArgs parsed, CancellationToken ct)
    {
        var detector = provider.GetRequiredService<IHardwareDetector>();
        var caps = await detector.DetectAsync(ct);

        if (parsed.HasFlag("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(caps, JsonOutOptions));
            return 0;
        }

        Console.WriteLine("Detected Encoders:");
        foreach (var enc in caps.Encoders)
        {
            var status = enc.IsAvailable ? "AVAILABLE" : "unavailable";
            var kind = enc.IsHardwareAccelerated ? "HW" : "CPU";
            Console.WriteLine($"  {enc.Name,-14} [{kind,-3}] {status,-11} {enc.Vendor} - {enc.Codec}");
        }
        return 0;
    }

    private static async Task<int> HandleDependenciesAsync(IServiceProvider provider, ParsedArgs parsed, CancellationToken ct)
    {
        var depMgr = provider.GetRequiredService<IDependencyManager>();
        var info = await depMgr.DetectAsync(forceRefresh: parsed.HasFlag("check"), ct);

        if (parsed.HasFlag("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                status = info.Status.ToString(),
                source = info.Source.ToString(),
                ffmpegPath = info.FFmpegPath,
                ffprobePath = info.FFprobePath,
                ffmpegVersion = info.FFmpegVersion,
                ffprobeVersion = info.FFprobeVersion,
                architecture = info.Architecture,
                encoderCount = info.AvailableEncoders.Count,
                decoderCount = info.AvailableDecoders.Count,
                message = info.Message
            }, JsonOutOptions));
            return info.IsUsable ? 0 : 3;
        }

        Console.WriteLine($"Status:       {info.Status}");
        Console.WriteLine($"Source:       {info.Source}");
        Console.WriteLine($"Architecture: {info.Architecture}");
        Console.WriteLine($"FFmpeg:       {info.FFmpegPath ?? "(not found)"}");
        Console.WriteLine($"  Version:    {info.FFmpegVersion ?? "-"}");
        Console.WriteLine($"FFprobe:      {info.FFprobePath ?? "(not found)"}");
        Console.WriteLine($"  Version:    {info.FFprobeVersion ?? "-"}");
        if (parsed.HasFlag("info") || parsed.HasFlag("verbose"))
        {
            Console.WriteLine($"Encoders:     {info.AvailableEncoders.Count}");
            Console.WriteLine($"Decoders:     {info.AvailableDecoders.Count}");
        }
        Console.WriteLine($"Message:      {info.Message}");
        return info.IsUsable ? 0 : 3;
    }

    private static async Task<int> HandleInfoAsync(IServiceProvider provider, ParsedArgs parsed, CancellationToken ct)
    {
        var file = parsed.Positionals.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(file))
        {
            Console.Error.WriteLine("Usage: usemi-converter info <file> [--json]");
            return 2;
        }

        var probe = provider.GetRequiredService<IMediaProbeService>();
        var info = await probe.ProbeAsync(file, ct);

        if (parsed.HasFlag("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(info, JsonOutOptions));
            return 0;
        }

        Console.WriteLine($"File:        {info.FileName}");
        Console.WriteLine($"Type:        {info.MediaType}");
        Console.WriteLine($"Format:      {info.FormatName ?? info.Extension}");
        Console.WriteLine($"Size:        {info.FileSizeDisplay}");
        Console.WriteLine($"Duration:    {info.DurationDisplay}");
        Console.WriteLine($"Resolution:  {info.ResolutionDisplay}");
        Console.WriteLine($"Frame Rate:  {(info.FrameRate is > 0 ? $"{info.FrameRate} fps" : "-")}");
        Console.WriteLine($"Video Codec: {info.VideoCodec ?? "-"}");
        Console.WriteLine($"Audio Codec: {info.AudioCodec ?? "-"}");
        Console.WriteLine($"Channels:    {info.AudioChannels?.ToString() ?? "-"}");
        Console.WriteLine($"Sample Rate: {(info.SampleRate is > 0 ? $"{info.SampleRate} Hz" : "-")}");
        Console.WriteLine($"Bitrate:     {(info.BitRate is > 0 ? $"{info.BitRate / 1000} kbps" : "-")}");
        return 0;
    }

    private static async Task<int> HandleConvertAsync(IServiceProvider provider, ParsedArgs parsed, CancellationToken ct)
    {
        var input = parsed.Positionals.FirstOrDefault();
        var toFormat = parsed.GetOption("to");

        if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(toFormat))
        {
            Console.Error.WriteLine("Usage: usemi-converter convert <input> --to <format> [options]");
            return 2;
        }

        var options = BuildOptions(provider, parsed, toFormat);
        var outputPath = ResolveOutputPath(input, toFormat, parsed.GetOption("output"), options.CollisionPolicy);
        var probe = provider.GetRequiredService<IMediaProbeService>();
        var engine = provider.GetRequiredService<IConversionEngine>();

        MediaInfo? sourceInfo = null;
        try { sourceInfo = await probe.ProbeAsync(input, ct); } catch { }

        var job = new ConversionJob
        {
            InputPath = Path.GetFullPath(input),
            OutputPath = outputPath,
            Options = options,
            SourceInfo = sourceInfo
        };

        var quiet = parsed.HasFlag("quiet") || parsed.HasFlag("json");
        var progress = quiet ? null : new Progress<ConversionProgress>(p =>
        {
            if (!string.IsNullOrWhiteSpace(p.StatusMessage) && p.Percent == 0)
                Console.Error.WriteLine($"Warning: {p.StatusMessage}");
            else
                Console.Write($"\rProgress: {p.Percent,5:0.0}%  Speed: {p.Speed ?? "-"}   ");
        });

        var result = await engine.ConvertAsync(job, progress, ct);
        if (!quiet) Console.WriteLine();

        if (parsed.HasFlag("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(result, JsonOutOptions));
        }
        else if (result.Success)
        {
            Console.WriteLine($"Completed: {result.OutputPath} ({MediaInfo.FormatBytes(result.OutputSizeBytes)}) in {result.Duration.TotalSeconds:0.0}s [{result.UsedEncoder}]");
        }
        else if (result.Cancelled)
        {
            Console.Error.WriteLine("Conversion cancelled.");
            return 130;
        }
        else
        {
            Console.Error.WriteLine($"Conversion failed: {result.ErrorMessage}");
            if (parsed.HasFlag("verbose") && !string.IsNullOrWhiteSpace(result.DiagnosticOutput))
                Console.Error.WriteLine(result.DiagnosticOutput);
        }

        return result.Success ? 0 : 1;
    }

    private static async Task<int> HandleBatchAsync(IServiceProvider provider, ParsedArgs parsed, CancellationToken ct)
    {
        var folder = parsed.Positionals.FirstOrDefault();
        var toFormat = parsed.GetOption("to");

        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder) || string.IsNullOrWhiteSpace(toFormat))
        {
            Console.Error.WriteLine("Usage: usemi-converter batch <directory> --to <format> [--recursive] [options]");
            return 2;
        }

        var searchOption = parsed.HasFlag("recursive") ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.EnumerateFiles(folder, "*", searchOption)
            .Where(FormatCatalog.IsSupportedExtension)
            .ToList();

        var options = BuildOptions(provider, parsed, toFormat);
        var outputDir = parsed.GetOption("output");
        var probe = provider.GetRequiredService<IMediaProbeService>();
        var engine = provider.GetRequiredService<IConversionEngine>();

        int succeeded = 0, failed = 0;
        var results = new List<ConversionResult>();

        for (var i = 0; i < files.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var input = files[i];
            var outPath = PathValidator.BuildOutputPath(input, toFormat, outputDir, collisionPolicy: options.CollisionPolicy);
            MediaInfo? info = null;
            try { info = await probe.ProbeAsync(input, ct); } catch { }

            var job = new ConversionJob
            {
                InputPath = input,
                OutputPath = outPath,
                Options = options.Clone(),
                SourceInfo = info
            };

            if (!parsed.HasFlag("quiet") && !parsed.HasFlag("json"))
                Console.WriteLine($"[{i + 1}/{files.Count}] {Path.GetFileName(input)} -> {Path.GetFileName(outPath)}");

            var result = await engine.ConvertAsync(job, progress: null, ct);
            results.Add(result);
            if (result.Success) succeeded++;
            else failed++;
        }

        if (parsed.HasFlag("json"))
            Console.WriteLine(JsonSerializer.Serialize(new { total = files.Count, succeeded, failed, results }, JsonOutOptions));
        else
            Console.WriteLine($"Batch finished: {succeeded} succeeded, {failed} failed (total: {files.Count}).");

        return failed == 0 ? 0 : 1;
    }

    private static ConversionOptions BuildOptions(IServiceProvider provider, ParsedArgs parsed, string toFormat)
    {
        var opts = new ConversionOptions
        {
            TargetFormat = FormatCatalog.NormalizeExtension(toFormat),
            ResolutionPreset = parsed.GetOption("resolution") ?? "original",
            FpsPreset = parsed.GetOption("fps") ?? "original",
            Quality = FormatCatalog.ParseQualityProfile(parsed.GetOption("quality")),
            EncoderPreference = FormatCatalog.ParseEncoderPreference(parsed.GetOption("encoder")),
            PreserveMetadata = !parsed.HasFlag("no-metadata"),
            CollisionPolicy = parsed.HasFlag("overwrite") ? CollisionPolicy.Overwrite : CollisionPolicy.Rename
        };

        var presetName = parsed.GetOption("preset");
        if (!string.IsNullOrWhiteSpace(presetName))
        {
            var preset = BuiltInPresets.All.FirstOrDefault(p => p.Name.Equals(presetName, StringComparison.OrdinalIgnoreCase));
            if (preset is not null)
            {
                opts.Quality = preset.Options.Quality;
                opts.Crf = preset.Options.Crf;
                opts.EncoderPreset = preset.Options.EncoderPreset;
                opts.AudioBitrateKbps = preset.Options.AudioBitrateKbps;
                opts.ImageQuality = preset.Options.ImageQuality;
                opts.PresetName = preset.Name;
            }
        }

        if (int.TryParse(parsed.GetOption("threads"), out var threads) && threads > 0)
            opts.Threads = threads;

        return opts;
    }

    private static string ResolveOutputPath(string input, string toFormat, string? outputArg, CollisionPolicy policy)
    {
        if (string.IsNullOrWhiteSpace(outputArg))
            return PathValidator.BuildOutputPath(input, toFormat, collisionPolicy: policy);

        if (Directory.Exists(outputArg) || outputArg.EndsWith(Path.DirectorySeparatorChar) || outputArg.EndsWith('/'))
            return PathValidator.BuildOutputPath(input, toFormat, outputArg, collisionPolicy: policy);

        return Path.GetFullPath(outputArg);
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: '{command}'. Run '{AppMetadata.CliExecutableName} --help' for usage.");
        return 2;
    }

    private static void PrintHelp()
    {
        Console.WriteLine($"""
            {AppMetadata.ProductName} CLI ({AppMetadata.CliExecutableName} {AppMetadata.Version})

            Usage:
              {AppMetadata.CliExecutableName} <command> [options]

            Commands:
              convert <file> --to <fmt>   Convert a single media file
              batch <dir> --to <fmt>      Convert all supported files in a directory
              info <file>                 Inspect media file metadata using FFprobe
              formats                     List supported video, audio, and image formats
              hardware                    List available CPU and hardware encoders
              dependencies                Check FFmpeg and FFprobe status

            Options:
              --to <format>               Target format (mp4, mkv, mp3, webp, ...)
              --output <path>             Output file or directory
              --overwrite                 Overwrite existing output file
              --resolution <res>          original, 480p, 720p, 1080p, 1440p, 2160p, WxH
              --fps <fps>                 original, 24, 30, 60, or custom
              --quality <profile>         fast, balanced, high, max, small, original
              --encoder <enc>             auto, cpu, nvenc, qsv
              --preset <name>             Built-in preset name
              --threads <n>               Number of encoding threads
              --no-metadata               Strip metadata from output
              --recursive                 Scan subdirectories (batch only)
              --check                     Force refresh dependency detection
              --info                      Show extended dependency info
              --json                      Output result as JSON
              --quiet                     Suppress progress output
              --verbose                   Show detailed diagnostic output
              --help, -h                  Show this help message
              --version, -v               Show version information
            """);
    }

    private sealed class ParsedArgs
    {
        public List<string> Positionals { get; } = [];
        public Dictionary<string, string?> Options { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool HasFlag(string name) => Options.ContainsKey(name);
        public string? GetOption(string name) => Options.TryGetValue(name, out var val) ? val : null;
    }

    private static ParsedArgs ParseArgs(string[] args)
    {
        var result = new ParsedArgs();
        for (var i = 0; i < args.Length; i++)
        {
            var token = args[i];
            if (token.StartsWith("--", StringComparison.Ordinal))
            {
                var key = token[2..];
                var eq = key.IndexOf('=');
                if (eq > 0)
                {
                    result.Options[key[..eq]] = key[(eq + 1)..];
                }
                else if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    result.Options[key] = args[++i];
                }
                else
                {
                    result.Options[key] = null;
                }
            }
            else
            {
                result.Positionals.Add(token);
            }
        }
        return result;
    }
}
