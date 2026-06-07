using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using MqttWidgetProvider.Models;
using MqttWidgetProvider.Services;
using MqttWidgetProvider.ViewModels;

namespace MqttWidgetProvider;

public partial class App : Application
{
    public static IHost HostInstance { get; private set; } = default!;
    private Window? _window;

    public App()
    {
        InitializeComponent();

        HostInstance = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.SetBasePath(AppContext.BaseDirectory)
                   .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
            })
            .ConfigureServices((context, services) =>
            {
                services.Configure<AppConfig>(context.Configuration);

                services.AddSingleton<ConfigFileService>();
                services.AddSingleton<ConfigSaveScheduler>();
                services.AddSingleton<WidgetStateStore>();
                services.AddSingleton<AdaptiveCardFactory>();
                services.AddSingleton<WidgetRefreshCoordinator>();
                services.AddSingleton<WidgetProvider>();

                services.AddSingleton<MainViewModel>();
                services.AddSingleton<SettingsViewModel>();

                services.AddHostedService<MqttMonitorService>();
            })
            .Build();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        await HostInstance.StartAsync();

        _window = new MainWindow();
        _window.Activate();
    }
}
