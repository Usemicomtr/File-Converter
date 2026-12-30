using System.Text.Json;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Interfaces;
using Usemi.FileConverter.Core.Presets;

namespace Usemi.FileConverter.Infrastructure.Configuration;

public sealed class JsonPresetRepository : IPresetRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _presetsPath;

    public JsonPresetRepository(string? presetsPath = null)
    {
        _presetsPath = string.IsNullOrWhiteSpace(presetsPath) ? AppMetadata.GetPresetsPath() : presetsPath;
    }

    public async Task<IReadOnlyList<ConversionPreset>> LoadCustomPresetsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_presetsPath))
            return [];

        try
        {
            await using var stream = File.OpenRead(_presetsPath);
            var list = await JsonSerializer.DeserializeAsync<List<ConversionPreset>>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return list?.Where(p => !string.IsNullOrWhiteSpace(p.Name)).ToList() ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task SaveCustomPresetsAsync(IEnumerable<ConversionPreset> presets, CancellationToken cancellationToken = default)
    {
        var dir = Path.GetDirectoryName(_presetsPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var customOnly = presets.Where(p => !p.IsBuiltIn).ToList();
        var temp = $"{_presetsPath}.tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, customOnly, JsonOptions, cancellationToken).ConfigureAwait(false);
        }

        File.Move(temp, _presetsPath, overwrite: true);
    }

    public async Task ExportAsync(string filePath, IEnumerable<ConversionPreset> presets, CancellationToken cancellationToken = default)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, presets.ToList(), JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ConversionPreset>> ImportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(filePath);
        var imported = await JsonSerializer.DeserializeAsync<List<ConversionPreset>>(stream, JsonOptions, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidDataException("Preset file is invalid.");

        var valid = imported
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) && p.Options is not null)
            .Select(p =>
            {
                p.Id = string.IsNullOrWhiteSpace(p.Id) ? Guid.NewGuid().ToString("N") : p.Id;
                p.IsBuiltIn = false;
                return p;
            })
            .ToList();

        if (valid.Count == 0)
            throw new InvalidDataException("No valid presets found in the selected file.");

        return valid;
    }
}
