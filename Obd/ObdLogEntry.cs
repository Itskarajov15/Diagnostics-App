using System.Text.Json.Serialization;

namespace CarApp.Obd;

/// <summary>
/// Represents a single recorded OBD command/response pair.
/// Used for JSON Lines serialization in recording and replay.
/// </summary>
public sealed record ObdLogEntry
{
    /// <summary>
    /// ISO 8601 timestamp when the command was sent.
    /// </summary>
    [JsonPropertyName("ts")]
    public required string Timestamp { get; init; }

    /// <summary>
    /// Normalized command (trimmed, uppercase).
    /// </summary>
    [JsonPropertyName("cmd")]
    public required string Command { get; init; }

    /// <summary>
    /// Cleaned response (no control characters).
    /// </summary>
    [JsonPropertyName("resp")]
    public required string Response { get; init; }
}
