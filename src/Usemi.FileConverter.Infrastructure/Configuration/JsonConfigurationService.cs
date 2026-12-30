using System.Text.Json;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Configuration;
using Usemi.FileConverter.Core.Interfaces;

namespace Usemi.FileConverter.Infrastructure.Configuration;

public sealed class JsonConfigurationService : IConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _configPath;

    public JsonConfigurationService(string? configPath = null)
    {
        _configPath = string.IsNullOrWhiteSpace(configPath) ? AppMetadata.GetConfigPath() : configPath;
        Current = new AppConfiguration();
        Current.Normalize();
    }

    public AppConfiguration Current { get; private set; }

    public async Task<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_configPath))
        {
            Current = new AppConfiguration();
            Current.Normalize();
            return Current;
        }

        try
        {
            await using var stream = File.OpenRead(_configPath);
            var loaded = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            Current = loaded ?? new AppConfiguration();
            Current.Normalize();
            return Current;
        }
        catch
        {
            // Recover safely from corrupted configuration file without silently destroying it
            try
            {
                var backup = $"{_configPath}.corrupted-{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
                File.Copy(_configPath, backup, overwrite: true);
            }
            catch
            {
                // Ignore backup errors
            }

            Current = new AppConfiguration();
            Current.Normalize();
            return Current;
        }
    }

    public async Task SaveAsync(AppConfiguration config, CancellationToken cancellationToken = default)
    {
        config.Normalize();
        var dir = Path.GetDirectoryName(_configPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var temp = $"{_configPath}.tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, config, JsonOptions, cancellationToken).ConfigureAwait(false);
        }

        File.Move(temp, _configPath, overwrite: true);
        Current = config;
    }

    public async Task ExportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, Current, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppConfiguration> ImportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(filePath);
        var imported = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, JsonOptions, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidDataException("Configuration file is empty or invalid.");

        await SaveAsync(imported, cancellationToken).ConfigureAwait(false);
        return imported;
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        var defaults = new AppConfiguration();
        await SaveAsync(defaults, cancellationToken).ConfigureAwait(false);
    }
}
