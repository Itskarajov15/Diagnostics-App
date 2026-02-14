namespace CarApp.Obd;

/// <summary>
/// Defines the operating mode for OBD transport.
/// </summary>
public enum ObdTransportMode
{
    /// <summary>
    /// Use real BLE hardware - production mode.
    /// </summary>
    Real,

    /// <summary>
    /// Use real hardware while recording all interactions.
    /// </summary>
    Recording,

    /// <summary>
    /// Replay previously recorded interactions - no hardware needed.
    /// </summary>
    Replay
}
