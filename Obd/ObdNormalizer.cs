namespace CarApp.Obd;

/// <summary>
/// Provides normalization utilities for OBD commands and responses.
/// Ensures consistent formatting across all transport implementations.
/// </summary>
public static class ObdNormalizer
{
    /// <summary>
    /// Normalizes an OBD command: trims whitespace and converts to uppercase.
    /// </summary>
    public static string NormalizeCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return string.Empty;

        return command.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Cleans an OBD response: removes carriage returns, newlines, and prompt characters.
    /// </summary>
    public static string CleanResponse(string response)
    {
        if (string.IsNullOrEmpty(response))
            return string.Empty;

        // Remove common control characters from ELM327 responses
        return response
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty)
            .Replace(">", string.Empty)
            .Trim();
    }
}
