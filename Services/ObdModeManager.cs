using CarApp.Obd;

namespace CarApp.Services;

/// <summary>
/// Manages the current OBD transport mode and creates transport instances.
/// Allows runtime switching between Real, Recording, and Replay modes.
/// </summary>
public class ObdModeManager
{
    private ObdTransportMode _currentMode;
    private readonly string _logFilePath;

    public ObdModeManager()
    {
        // Default to Replay mode for development (no hardware needed)
        _currentMode = ObdTransportMode.Replay;

        // Default log file path
        _logFilePath = Path.Combine(FileSystem.AppDataDirectory, RecordingObdTransport.DefaultLogFileName);
    }

    /// <summary>
    /// Gets or sets the current transport mode.
    /// </summary>
    public ObdTransportMode CurrentMode
    {
        get => _currentMode;
        set
        {
            _currentMode = value;
            // Persist to preferences
            Preferences.Set("ObdTransportMode", value.ToString());
        }
    }

    /// <summary>
    /// Path to the recording/replay file.
    /// </summary>
    public string LogFilePath => _logFilePath;

    /// <summary>
    /// Creates a new transport instance based on the current mode.
    /// </summary>
    public IObdTransport CreateTransport(IServiceProvider serviceProvider)
    {
        return _currentMode switch
        {
            ObdTransportMode.Real => CreateRealTransport(serviceProvider),
            ObdTransportMode.Recording => CreateRecordingTransport(serviceProvider),
            ObdTransportMode.Replay => CreateReplayTransport(),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private IObdTransport CreateRealTransport(IServiceProvider serviceProvider)
    {
        var bleClient = serviceProvider.GetRequiredService<IBleObdClient>();
        return new RealObdTransport(bleClient);
    }

    private IObdTransport CreateRecordingTransport(IServiceProvider serviceProvider)
    {
        var bleClient = serviceProvider.GetRequiredService<IBleObdClient>();
        var realTransport = new RealObdTransport(bleClient);
        return new RecordingObdTransport(realTransport, _logFilePath);
    }

    private IObdTransport CreateReplayTransport()
    {
        return new ReplayObdTransport(_logFilePath);
    }

    /// <summary>
    /// Loads the mode from persisted preferences.
    /// </summary>
    public void LoadFromPreferences()
    {
        var modeString = Preferences.Get("ObdTransportMode", ObdTransportMode.Replay.ToString());
        if (Enum.TryParse<ObdTransportMode>(modeString, out var mode))
        {
            _currentMode = mode;
        }
    }
}
