using Microsoft.Extensions.DependencyInjection;

namespace CarApp.Obd;

/// <summary>
/// Extension methods for configuring OBD transport services.
/// </summary>
public static class ObdServiceExtensions
{
    /// <summary>
    /// Adds OBD transport services to the dependency injection container.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="mode">Operating mode for the transport</param>
    /// <param name="logFilePath">Optional custom path for recording/replay file</param>
    public static IServiceCollection AddObdTransport(
        this IServiceCollection services,
        ObdTransportMode mode,
        string? logFilePath = null)
    {
        switch (mode)
        {
            case ObdTransportMode.Real:
                // Register only the real transport
                // Note: IBleObdClient must be registered separately by the app
                services.AddSingleton<IObdTransport>(sp =>
                {
                    var bleClient = sp.GetRequiredService<IBleObdClient>();
                    return new RealObdTransport(bleClient);
                });
                break;

            case ObdTransportMode.Recording:
                // Register real transport wrapped in recording decorator
                // Note: IBleObdClient must be registered separately by the app
                services.AddSingleton<IObdTransport>(sp =>
                {
                    var bleClient = sp.GetRequiredService<IBleObdClient>();
                    var realTransport = new RealObdTransport(bleClient);
                    return new RecordingObdTransport(realTransport, logFilePath);
                });
                break;

            case ObdTransportMode.Replay:
                // Register replay transport - no hardware needed
                services.AddSingleton<IObdTransport>(sp =>
                {
                    return new ReplayObdTransport(logFilePath);
                });
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }

        return services;
    }

    /// <summary>
    /// Adds OBD transport with mode determined at runtime via a factory.
    /// Useful when mode is loaded from configuration or settings.
    /// </summary>
    public static IServiceCollection AddObdTransport(
        this IServiceCollection services,
        Func<IServiceProvider, ObdTransportMode> modeFactory,
        string? logFilePath = null)
    {
        services.AddSingleton<IObdTransport>(sp =>
        {
            var mode = modeFactory(sp);

            return mode switch
            {
                ObdTransportMode.Real =>
                    new RealObdTransport(sp.GetRequiredService<IBleObdClient>()),

                ObdTransportMode.Recording =>
                    new RecordingObdTransport(
                        new RealObdTransport(sp.GetRequiredService<IBleObdClient>()),
                        logFilePath),

                ObdTransportMode.Replay =>
                    new ReplayObdTransport(logFilePath),

                _ => throw new ArgumentOutOfRangeException(nameof(mode))
            };
        });

        return services;
    }
}
