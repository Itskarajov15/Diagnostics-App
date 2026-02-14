using System.Text.Json;

namespace CarApp.Obd;

/// <summary>
/// Transport that replays recorded OBD responses from a JSON Lines file.
/// Enables development and testing without physical OBD hardware.
///
/// For repeated commands (e.g., polling RPM with "010C"), responses are returned
/// sequentially in the order they were recorded, then the queue wraps around.
///
/// Thread-safe access to response queues using locks.
/// </summary>
public sealed class ReplayObdTransport : IObdTransport
{
    private readonly string _logFilePath;

    // Maps normalized command -> queue of responses
    // Using ConcurrentDictionary-like access with locks for queue operations
    private readonly Dictionary<string, Queue<string>> _responseQueues = new();
    private readonly Dictionary<string, List<string>> _originalResponses = new();
    private readonly object _queueLock = new();

    private bool _isLoaded;

    // Response returned when command is not found in recording
    public const string NotFoundResponse = "NO DATA";

    public ReplayObdTransport(string? logFilePath = null)
    {
        _logFilePath = logFilePath ?? Path.Combine(
            FileSystem.AppDataDirectory,
            RecordingObdTransport.DefaultLogFileName);
    }

    /// <summary>
    /// Path to the replay file.
    /// </summary>
    public string LogFilePath => _logFilePath;

    public async Task<string> SendCommandAsync(string command, CancellationToken ct = default)
    {
        // Ensure data is loaded (lazy load on first command)
        if (!_isLoaded)
        {
            await LoadRecordingAsync(ct).ConfigureAwait(false);
        }

        var normalizedCommand = ObdNormalizer.NormalizeCommand(command);

        return GetNextResponse(normalizedCommand);
    }

    /// <summary>
    /// Loads the recording file and builds response queues.
    /// Safe to call multiple times; only loads once.
    /// </summary>
    public async Task LoadRecordingAsync(CancellationToken ct = default)
    {
        lock (_queueLock)
        {
            if (_isLoaded) return;
        }

        var entries = await ReadEntriesAsync(ct).ConfigureAwait(false);

        lock (_queueLock)
        {
            if (_isLoaded) return; // Double-check after acquiring lock

            _responseQueues.Clear();
            _originalResponses.Clear();

            // Group responses by command, preserving order
            foreach (var entry in entries)
            {
                var cmd = entry.Command;

                if (!_originalResponses.TryGetValue(cmd, out var list))
                {
                    list = new List<string>();
                    _originalResponses[cmd] = list;
                    _responseQueues[cmd] = new Queue<string>();
                }

                list.Add(entry.Response);
                _responseQueues[cmd].Enqueue(entry.Response);
            }

            _isLoaded = true;
        }
    }

    private async Task<List<ObdLogEntry>> ReadEntriesAsync(CancellationToken ct)
    {
        var entries = new List<ObdLogEntry>();

        if (!File.Exists(_logFilePath))
        {
            // File doesn't exist - return empty list, don't crash
            return entries;
        }

        try
        {
            // Read all lines asynchronously
            var lines = await File.ReadAllLinesAsync(_logFilePath, ct).ConfigureAwait(false);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var entry = JsonSerializer.Deserialize<ObdLogEntry>(line);
                    if (entry is not null)
                    {
                        entries.Add(entry);
                    }
                }
                catch (JsonException)
                {
                    // Skip malformed lines - don't crash on bad data
                    continue;
                }
            }
        }
        catch (IOException)
        {
            // File access error - return what we have
        }

        return entries;
    }

    private string GetNextResponse(string normalizedCommand)
    {
        lock (_queueLock)
        {
            if (!_responseQueues.TryGetValue(normalizedCommand, out var queue))
            {
                // Command not found in recording
                return NotFoundResponse;
            }

            if (queue.Count == 0)
            {
                // Queue exhausted - refill from original responses for wrap-around
                if (_originalResponses.TryGetValue(normalizedCommand, out var original))
                {
                    foreach (var resp in original)
                    {
                        queue.Enqueue(resp);
                    }
                }

                // If still empty after refill, return not found
                if (queue.Count == 0)
                {
                    return NotFoundResponse;
                }
            }

            return queue.Dequeue();
        }
    }

    /// <summary>
    /// Gets all unique commands available in the loaded recording.
    /// </summary>
    public IReadOnlyCollection<string> GetAvailableCommands()
    {
        lock (_queueLock)
        {
            return _originalResponses.Keys.ToArray();
        }
    }

    /// <summary>
    /// Gets the count of recorded responses for a specific command.
    /// </summary>
    public int GetResponseCount(string command)
    {
        var normalized = ObdNormalizer.NormalizeCommand(command);

        lock (_queueLock)
        {
            return _originalResponses.TryGetValue(normalized, out var list)
                ? list.Count
                : 0;
        }
    }

    /// <summary>
    /// Resets all queues to their original state (start from beginning).
    /// </summary>
    public void ResetPlayback()
    {
        lock (_queueLock)
        {
            foreach (var kvp in _originalResponses)
            {
                var queue = _responseQueues[kvp.Key];
                queue.Clear();

                foreach (var resp in kvp.Value)
                {
                    queue.Enqueue(resp);
                }
            }
        }
    }
}
