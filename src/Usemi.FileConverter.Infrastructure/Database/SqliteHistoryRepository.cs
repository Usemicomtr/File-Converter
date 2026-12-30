using Microsoft.Data.Sqlite;
using Usemi.FileConverter.Core;
using Usemi.FileConverter.Core.Dependencies;
using Usemi.FileConverter.Core.Interfaces;
using Usemi.FileConverter.Core.Media;

namespace Usemi.FileConverter.Infrastructure.Database;

public sealed class SqliteHistoryRepository : IHistoryRepository
{
    private readonly string _connectionString;
    private readonly string _dbPath;
    private bool _initialized;

    public SqliteHistoryRepository(string? databasePath = null)
    {
        _dbPath = string.IsNullOrWhiteSpace(databasePath) ? AppMetadata.GetDatabasePath() : databasePath;
        _connectionString = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
            return;

        var dir = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            CREATE TABLE IF NOT EXISTS history (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                source_path TEXT NOT NULL,
                source_file_name TEXT NOT NULL,
                output_path TEXT NOT NULL,
                input_format TEXT NOT NULL,
                output_format TEXT NOT NULL,
                input_size_bytes INTEGER NOT NULL,
                output_size_bytes INTEGER NOT NULL,
                conversion_duration_ms INTEGER NOT NULL,
                conversion_date TEXT NOT NULL,
                status TEXT NOT NULL,
                encoder TEXT,
                preset_name TEXT,
                error_message TEXT
            );
            CREATE INDEX IF NOT EXISTS idx_history_date ON history(conversion_date DESC);
            CREATE INDEX IF NOT EXISTS idx_history_status ON history(status);
            """;

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        _initialized = true;
    }

    public async Task<long> AddAsync(HistoryRecord record, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            INSERT INTO history (
                source_path, source_file_name, output_path, input_format, output_format,
                input_size_bytes, output_size_bytes, conversion_duration_ms, conversion_date,
                status, encoder, preset_name, error_message
            ) VALUES (
                $source_path, $source_file_name, $output_path, $input_format, $output_format,
                $input_size_bytes, $output_size_bytes, $conversion_duration_ms, $conversion_date,
                $status, $encoder, $preset_name, $error_message
            );
            SELECT last_insert_rowid();
            """;

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$source_path", record.SourcePath);
        cmd.Parameters.AddWithValue("$source_file_name", record.SourceFileName);
        cmd.Parameters.AddWithValue("$output_path", record.OutputPath);
        cmd.Parameters.AddWithValue("$input_format", record.InputFormat);
        cmd.Parameters.AddWithValue("$output_format", record.OutputFormat);
        cmd.Parameters.AddWithValue("$input_size_bytes", record.InputSizeBytes);
        cmd.Parameters.AddWithValue("$output_size_bytes", record.OutputSizeBytes);
        cmd.Parameters.AddWithValue("$conversion_duration_ms", (long)record.ConversionDuration.TotalMilliseconds);
        cmd.Parameters.AddWithValue("$conversion_date", record.ConversionDate.ToString("O"));
        cmd.Parameters.AddWithValue("$status", record.Status.ToString());
        cmd.Parameters.AddWithValue("$encoder", (object?)record.Encoder ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$preset_name", (object?)record.PresetName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$error_message", (object?)record.ErrorMessage ?? DBNull.Value);

        var result = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt64(result);
    }

    public async Task<IReadOnlyList<HistoryRecord>> GetAllAsync(
        string? search = null,
        ConversionStatus? statusFilter = null,
        int limit = 500,
        CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        var clauses = new List<string>();
        await using var cmd = conn.CreateCommand();

        if (!string.IsNullOrWhiteSpace(search))
        {
            clauses.Add("(source_file_name LIKE $search OR input_format LIKE $search OR output_format LIKE $search OR encoder LIKE $search)");
            cmd.Parameters.AddWithValue("$search", $"%{search.Trim()}%");
        }

        if (statusFilter is not null)
        {
            clauses.Add("status = $status");
            cmd.Parameters.AddWithValue("$status", statusFilter.Value.ToString());
        }

        var where = clauses.Count > 0 ? $"WHERE {string.Join(" AND ", clauses)}" : string.Empty;
        cmd.CommandText = $"""
            SELECT id, source_path, source_file_name, output_path, input_format, output_format,
                   input_size_bytes, output_size_bytes, conversion_duration_ms, conversion_date,
                   status, encoder, preset_name, error_message
            FROM history
            {where}
            ORDER BY conversion_date DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 5000));

        var list = new List<HistoryRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            Enum.TryParse<ConversionStatus>(reader.GetString(10), true, out var status);
            DateTimeOffset.TryParse(reader.GetString(9), out var date);

            list.Add(new HistoryRecord
            {
                Id = reader.GetInt64(0),
                SourcePath = reader.GetString(1),
                SourceFileName = reader.GetString(2),
                OutputPath = reader.GetString(3),
                InputFormat = reader.GetString(4),
                OutputFormat = reader.GetString(5),
                InputSizeBytes = reader.GetInt64(6),
                OutputSizeBytes = reader.GetInt64(7),
                ConversionDuration = TimeSpan.FromMilliseconds(reader.GetInt64(8)),
                ConversionDate = date,
                Status = status,
                Encoder = reader.IsDBNull(11) ? null : reader.GetString(11),
                PresetName = reader.IsDBNull(12) ? null : reader.GetString(12),
                ErrorMessage = reader.IsDBNull(13) ? null : reader.GetString(13)
            });
        }

        return list;
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM history WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM history;";
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
