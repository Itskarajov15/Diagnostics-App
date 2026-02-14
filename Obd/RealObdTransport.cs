namespace CarApp.Obd;

/// <summary>
/// Production transport that communicates with real OBD hardware via BLE.
/// Simply forwards commands to the underlying BLE client.
/// </summary>
public sealed class RealObdTransport : IObdTransport
{
    private readonly IBleObdClient _bleClient;

    public RealObdTransport(IBleObdClient bleClient)
    {
        _bleClient = bleClient ?? throw new ArgumentNullException(nameof(bleClient));
    }

    public async Task<string> SendCommandAsync(string command, CancellationToken ct = default)
    {
        var normalizedCommand = ObdNormalizer.NormalizeCommand(command);

        if (string.IsNullOrEmpty(normalizedCommand))
            throw new ArgumentException("Command cannot be empty", nameof(command));

        var response = await _bleClient.SendAsync(normalizedCommand, ct).ConfigureAwait(false);

        return ObdNormalizer.CleanResponse(response);
    }
}
