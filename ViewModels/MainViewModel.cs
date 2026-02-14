using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Input;
using CarApp.Obd;
using CarApp.Services;

namespace CarApp.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ObdModeManager _modeManager;
    private readonly IServiceProvider _serviceProvider;
    private IObdTransport? _transport;
    private CancellationTokenSource? _pollingCts;

    public MainViewModel(ObdModeManager modeManager, IServiceProvider serviceProvider)
    {
        _modeManager = modeManager;
        _serviceProvider = serviceProvider;

        // Initialize with current mode
        UpdateModeSelection(_modeManager.CurrentMode);
        RefreshTransport();

        // Commands
        ApplyModeCommand = new Command(async () => await ApplyModeAsync());
        SendCommandCommand = new Command(async () => await SendCommandAsync());
        QuickCommandCommand = new Command<string>(async (cmd) => await SendQuickCommandAsync(cmd));
        ClearRecordingCommand = new Command(async () => await ClearRecordingAsync());
        StartPollingCommand = new Command(async () => await StartPollingAsync());
        StopPollingCommand = new Command(StopPolling);
        ClearLogCommand = new Command(ClearLog);
    }

    #region Properties

    private bool _isRealMode;
    public bool IsRealMode
    {
        get => _isRealMode;
        set { _isRealMode = value; OnPropertyChanged(); }
    }

    private bool _isRecordingMode;
    public bool IsRecordingMode
    {
        get => _isRecordingMode;
        set { _isRecordingMode = value; OnPropertyChanged(); }
    }

    private bool _isReplayMode;
    public bool IsReplayMode
    {
        get => _isReplayMode;
        set { _isReplayMode = value; OnPropertyChanged(); }
    }

    private string _currentModeText = string.Empty;
    public string CurrentModeText
    {
        get => _currentModeText;
        set { _currentModeText = value; OnPropertyChanged(); }
    }

    private string _recordingFilePath = string.Empty;
    public string RecordingFilePath
    {
        get => _recordingFilePath;
        set { _recordingFilePath = value; OnPropertyChanged(); }
    }

    private string _commandText = "010C";
    public string CommandText
    {
        get => _commandText;
        set { _commandText = value; OnPropertyChanged(); }
    }

    private string _responseText = "---";
    public string ResponseText
    {
        get => _responseText;
        set { _responseText = value; OnPropertyChanged(); }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy)); }
    }

    public bool IsNotBusy => !_isBusy;

    private bool _isPolling;
    public bool IsPolling
    {
        get => _isPolling;
        set { _isPolling = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotPolling)); }
    }

    public bool IsNotPolling => !_isPolling;

    private string _rpmDisplayText = "----";
    public string RpmDisplayText
    {
        get => _rpmDisplayText;
        set { _rpmDisplayText = value; OnPropertyChanged(); }
    }

    private readonly StringBuilder _logBuilder = new();
    private string _logText = string.Empty;
    public string LogText
    {
        get => _logText;
        set { _logText = value; OnPropertyChanged(); }
    }

    #endregion

    #region Commands

    public ICommand ApplyModeCommand { get; }
    public ICommand SendCommandCommand { get; }
    public ICommand QuickCommandCommand { get; }
    public ICommand ClearRecordingCommand { get; }
    public ICommand StartPollingCommand { get; }
    public ICommand StopPollingCommand { get; }
    public ICommand ClearLogCommand { get; }

    #endregion

    #region Methods

    private void UpdateModeSelection(ObdTransportMode mode)
    {
        IsRealMode = mode == ObdTransportMode.Real;
        IsRecordingMode = mode == ObdTransportMode.Recording;
        IsReplayMode = mode == ObdTransportMode.Replay;
        CurrentModeText = $"Active: {mode}";
        RecordingFilePath = Path.Combine(FileSystem.AppDataDirectory, RecordingObdTransport.DefaultLogFileName);
    }

    private void RefreshTransport()
    {
        _transport = _modeManager.CreateTransport(_serviceProvider);
        AppendLog($"Transport created: {_modeManager.CurrentMode}");
    }

    private ObdTransportMode GetSelectedMode()
    {
        if (IsRealMode) return ObdTransportMode.Real;
        if (IsRecordingMode) return ObdTransportMode.Recording;
        return ObdTransportMode.Replay;
    }

    private async Task ApplyModeAsync()
    {
        var newMode = GetSelectedMode();
        _modeManager.CurrentMode = newMode;
        RefreshTransport();
        UpdateModeSelection(newMode);

        // If switching to replay, preload the data
        if (newMode == ObdTransportMode.Replay && _transport is ReplayObdTransport replay)
        {
            await replay.LoadRecordingAsync();
            var commands = replay.GetAvailableCommands();
            AppendLog($"Loaded replay with {commands.Count} unique commands");
        }

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Application.Current?.MainPage != null)
                await Application.Current.MainPage.DisplayAlert("Mode Changed", $"Now using {newMode} mode", "OK");
        });
    }

    private async Task SendCommandAsync()
    {
        if (string.IsNullOrWhiteSpace(CommandText) || _transport == null)
            return;

        await ExecuteCommandAsync(CommandText);
    }

    private async Task SendQuickCommandAsync(string command)
    {
        if (_transport == null) return;
        await ExecuteCommandAsync(command);
    }

    private async Task ExecuteCommandAsync(string command)
    {
        if (_transport == null) return;

        IsBusy = true;
        try
        {
            var normalized = ObdNormalizer.NormalizeCommand(command);
            AppendLog($"> {normalized}");

            var response = await _transport.SendCommandAsync(normalized);

            ResponseText = response;
            AppendLog($"< {response}");
        }
        catch (Exception ex)
        {
            ResponseText = $"ERROR: {ex.Message}";
            AppendLog($"! Error: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ClearRecordingAsync()
    {
        if (_transport is RecordingObdTransport recording)
        {
            await recording.ClearRecordingAsync();
            AppendLog("Recording cleared");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Shell.Current.DisplayAlert("Cleared", "Recording file has been cleared", "OK");
            });
        }
    }

    private async Task StartPollingAsync()
    {
        if (_transport == null) return;

        IsPolling = true;
        _pollingCts = new CancellationTokenSource();

        AppendLog("Polling started (010C - RPM)");

        try
        {
            while (!_pollingCts.Token.IsCancellationRequested)
            {
                var response = await _transport.SendCommandAsync("010C", _pollingCts.Token);

                // Parse RPM from response
                var rpm = ParseRpm(response);
                RpmDisplayText = rpm?.ToString() ?? "----";

                AppendLog($"RPM: {response} -> {RpmDisplayText}");

                await Task.Delay(500, _pollingCts.Token); // Poll every 500ms
            }
        }
        catch (OperationCanceledException)
        {
            AppendLog("Polling stopped");
        }
        catch (Exception ex)
        {
            AppendLog($"Polling error: {ex.Message}");
        }
        finally
        {
            IsPolling = false;
        }
    }

    private void StopPolling()
    {
        _pollingCts?.Cancel();
    }

    private static int? ParseRpm(string response)
    {
        // Parse RPM from response "410C1AF8" -> ((0x1A * 256) + 0xF8) / 4 = 1726
        if (response.Length >= 8 && response.StartsWith("410C"))
        {
            var hexValue = response.Substring(4, 4);
            if (int.TryParse(hexValue, System.Globalization.NumberStyles.HexNumber, null, out var value))
            {
                return value / 4;
            }
        }
        return null;
    }

    private void AppendLog(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        _logBuilder.AppendLine($"[{timestamp}] {message}");

        // Keep only last 50 lines
        var lines = _logBuilder.ToString().Split('\n');
        if (lines.Length > 50)
        {
            _logBuilder.Clear();
            foreach (var line in lines.Skip(lines.Length - 50))
            {
                _logBuilder.AppendLine(line.TrimEnd());
            }
        }

        LogText = _logBuilder.ToString();
    }

    private void ClearLog()
    {
        _logBuilder.Clear();
        LogText = string.Empty;
    }

    #endregion

    #region INotifyPropertyChanged

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion
}
