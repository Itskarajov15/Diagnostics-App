using CarApp.Obd;

namespace CarApp.Services;

/// <summary>
/// Mock BLE OBD client for development and testing.
/// Simulates realistic ELM327 adapter responses.
/// Replace this with your real BLE implementation for production.
/// </summary>
public class MockBleObdClient : IBleObdClient
{
    private readonly Random _random = new();
    private int _rpmBase = 800; // Idle RPM
    private int _speedKph = 0;
    private int _coolantTemp = 90; // Normal operating temperature

    public async Task<string> SendAsync(string command, CancellationToken ct = default)
    {
        // Simulate BLE communication delay
        await Task.Delay(_random.Next(20, 80), ct);

        var normalized = command.Trim().ToUpperInvariant();

        return normalized switch
        {
            // AT commands (adapter configuration)
            "ATZ" => SimulateReset(),
            "ATE0" => "OK",
            "ATE1" => "OK",
            "ATH0" => "OK",
            "ATH1" => "OK",
            "ATL0" => "OK",
            "ATL1" => "OK",
            "ATSP0" => "OK",
            "ATRV" => "12.6V",
            "ATI" => "ELM327 v1.5",

            // PID 01 - Mode 01 (Current Data)
            "0100" => "4100BE3FA813", // Supported PIDs 01-20
            "0101" => "41010007E500", // Monitor status
            "0104" => GenerateLoad(),  // Calculated engine load
            "0105" => GenerateCoolant(), // Engine coolant temperature
            "010C" => GenerateRpm(),   // Engine RPM
            "010D" => GenerateSpeed(), // Vehicle speed
            "010F" => GenerateIntakeTemp(), // Intake air temperature
            "0111" => GenerateThrottle(), // Throttle position

            // Unknown command
            _ => "NO DATA"
        };
    }

    private string SimulateReset()
    {
        // Reset simulation state
        _rpmBase = 800;
        _speedKph = 0;
        return "ELM327 v1.5\r\n>";
    }

    private string GenerateRpm()
    {
        // Simulate RPM varying around base (adds some randomness)
        _rpmBase += _random.Next(-50, 51);
        _rpmBase = Math.Clamp(_rpmBase, 700, 6500);

        // RPM formula: value = RPM * 4
        var value = _rpmBase * 4;
        return $"410C{value:X4}";
    }

    private string GenerateSpeed()
    {
        // Simulate speed changes
        if (_random.Next(10) > 7)
        {
            _speedKph += _random.Next(-5, 10);
            _speedKph = Math.Clamp(_speedKph, 0, 180);
        }

        return $"410D{_speedKph:X2}";
    }

    private string GenerateCoolant()
    {
        // Coolant temp formula: value = temp + 40
        _coolantTemp += _random.Next(-1, 2);
        _coolantTemp = Math.Clamp(_coolantTemp, 70, 110);

        var value = _coolantTemp + 40;
        return $"4105{value:X2}";
    }

    private string GenerateIntakeTemp()
    {
        // Intake temp formula: value = temp + 40
        var intakeTemp = 25 + _random.Next(-5, 10);
        var value = intakeTemp + 40;
        return $"410F{value:X2}";
    }

    private string GenerateLoad()
    {
        // Load percentage: value = load * 255 / 100
        var load = 20 + _random.Next(0, 40);
        var value = load * 255 / 100;
        return $"4104{value:X2}";
    }

    private string GenerateThrottle()
    {
        // Throttle percentage: value = throttle * 255 / 100
        var throttle = 15 + _random.Next(0, 30);
        var value = throttle * 255 / 100;
        return $"4111{value:X2}";
    }
}
