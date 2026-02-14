namespace CarApp.Obd;

/// <summary>
/// Abstraction for OBD-II communication transport.
/// Enables switching between real hardware, recording, and replay modes.
/// </summary>
public interface IObdTransport
{
    /// <summary>
    /// Sends an OBD command and returns the response.
    /// </summary>
    /// <param name="command">OBD command (e.g., "010C", "ATZ")</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Raw response string from the adapter</returns>
    Task<string> SendCommandAsync(string command, CancellationToken ct = default);
}
