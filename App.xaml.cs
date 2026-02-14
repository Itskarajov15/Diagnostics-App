using CarApp.Services;

namespace CarApp;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;

        // Initialize sample data on first run (for replay mode demo)
        Task.Run(async () => await SampleDataService.InitializeAsync());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Get MainPage from DI to ensure proper injection
        var mainPage = _serviceProvider.GetRequiredService<MainPage>();
        return new Window(new NavigationPage(mainPage));
    }
}
