using CarApp.Obd;
using CarApp.Services;
using CarApp.ViewModels;
using Microsoft.Extensions.Logging;

namespace CarApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Register services
        ConfigureServices(builder.Services);

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Register the mock BLE client (replace with real implementation when ready)
        services.AddSingleton<IBleObdClient, MockBleObdClient>();

        // Register OBD transport mode manager
        services.AddSingleton<ObdModeManager>();

        // Register OBD transport using mode manager
        services.AddSingleton<IObdTransport>(sp =>
        {
            var modeManager = sp.GetRequiredService<ObdModeManager>();
            return modeManager.CreateTransport(sp);
        });

        // Register view models
        services.AddSingleton<MainViewModel>();

        // Register pages
        services.AddSingleton<MainPage>();
    }
}
