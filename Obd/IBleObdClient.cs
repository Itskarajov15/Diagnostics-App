namespace CarApp.Obd;

/// <summary>
/// Interface representing the existing BLE transport layer.
/// Implement this to wrap your actual BLE communication code.
/// </summary>
public interface IBleObdClient
{
    /// <summary>
    /// Sends a raw command over BLE and returns the response.
    /// </summary>
    Task<string> SendAsync(string command, CancellationToken ct = default);
}
