using System.Text.Json;

namespace CarApp.Obd;

/// <summary>
/// Decorator that records all OBD commands and responses to a JSON Lines file.
/// Wraps another IObdTransport, forwarding commands while logging interactions.
///
/// Uses decorator pattern to add recording capability without modifying existing transports.
/// Thread-safe file writes using SemaphoreSlim.
/// </summary>
public sealed class RecordingObdTransport : IObdTransport, IAsyncDisposable
{
    private readonly IObdTransport _inner;
    private readonly string _logFilePath;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    // Default log file name
    public const string DefaultLogFileName = "obd_recording.jsonl";

    public RecordingObdTransport(IObdTransport inner, string? logFilePath = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        // Use provided path or default to app data directory
        _logFilePath = logFilePath ?? Path.Combine(
            FileSystem.AppDataDirectory,
            DefaultLogFileName);

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false // JSON Lines format: one JSON object per line
        };
    }

    /// <summary>
    /// Path to the recording file.
    /// </summary>
    public string LogFilePath => _logFilePath;

    public async Task<string> SendCommandAsync(string command, CancellationToken ct = default)
    {
        var normalizedCommand = ObdNormalizer.NormalizeCommand(command);

        // Forward to inner transport
        var response = await _inner.SendCommandAsync(normalizedCommand, ct).ConfigureAwait(false);

        // Clean the response for storage
        var cleanedResponse = ObdNormalizer.CleanResponse(response);

        // Record the interaction asynchronously
        var entry = new ObdLogEntry
        {
            Timestamp = DateTime.UtcNow.ToString("o"), // ISO 8601 format
            Command = normalizedCommand,
            Response = cleanedResponse
        };

        await WriteEntryAsync(entry, ct).ConfigureAwait(false);

        return response; // Return original cleaned response from inner transport
    }

    private async Task WriteEntryAsync(ObdLogEntry entry, CancellationToken ct)
    {
        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Ensure directory exists
            var directory = Path.GetDirectoryName(_logFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Serialize to JSON and append line
            var json = JsonSerializer.Serialize(entry, _jsonOptions);

            // Append line to file (creates file if doesn't exist)
            await File.AppendAllTextAsync(_logFilePath, json + Environment.NewLine, ct)
                .ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// Clears the recording file. Useful for starting a fresh recording session.
    /// </summary>
    public async Task ClearRecordingAsync(CancellationToken ct = default)
    {
        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (File.Exists(_logFilePath))
            {
                File.Delete(_logFilePath);
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            // Ensure all writes are complete before disposal
        }
        finally
        {
            _writeLock.Release();
            _writeLock.Dispose();
        }
    }
}
