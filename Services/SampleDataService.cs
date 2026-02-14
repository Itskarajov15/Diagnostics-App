using CarApp.Obd;

namespace CarApp.Services;

/// <summary>
/// Copies sample recording data to app data directory on first run.
/// This ensures replay mode works out of the box for demo purposes.
/// </summary>
public static class SampleDataService
{
    private const string SampleDataInitializedKey = "SampleDataInitialized";

    /// <summary>
    /// Initializes sample data if not already done.
    /// Should be called at app startup.
    /// </summary>
    public static async Task InitializeAsync()
    {
        // Check if already initialized
        if (Preferences.Get(SampleDataInitializedKey, false))
            return;

        try
        {
            var targetPath = Path.Combine(
                FileSystem.AppDataDirectory,
                RecordingObdTransport.DefaultLogFileName);

            // Only copy if target doesn't exist
            if (!File.Exists(targetPath))
            {
                // Read sample data from embedded resource
                using var stream = await FileSystem.OpenAppPackageFileAsync("sample_recording.jsonl");
                using var reader = new StreamReader(stream);
                var content = await reader.ReadToEndAsync();

                // Ensure directory exists
                var directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Write to app data
                await File.WriteAllTextAsync(targetPath, content);
            }

            Preferences.Set(SampleDataInitializedKey, true);
        }
        catch (Exception)
        {
            // Silently fail - sample data is not critical
        }
    }
}
