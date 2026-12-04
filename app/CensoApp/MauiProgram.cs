using CensoApp.Config;
using CensoApp.Services;
using CensoApp.Services.Interfaces;
using CensoApp.ViewModels;
using CensoApp.Views;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;

namespace CensoApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiMaps()
            .UseLocalNotification()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<ISessionService, SessionService>();
        builder.Services.AddSingleton<ILocalDatabaseService, LocalDatabaseService>();
        builder.Services.AddSingleton<IConnectivityService, ConnectivityService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<CensoApp.Services.Interfaces.INotificationService, NotificationService>();
        builder.Services.AddSingleton<IMediaService, MediaService>();
        builder.Services.AddSingleton<ILocationService, LocationService>();
        builder.Services.AddSingleton<ISyncService, SyncService>();

        builder.Services.AddTransient<AuthHandler>();
        builder.Services.AddHttpClient<IApiService, ApiService>(client =>
        {
            client.BaseAddress = new Uri(ApiConfig.BaseUrl);
            client.Timeout = ApiConfig.RequestTimeout;
        }).AddHttpMessageHandler<AuthHandler>();

        builder.Services.AddSingleton<AppShell>();

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<PersonasListViewModel>();
        builder.Services.AddTransient<PersonaDetailViewModel>();
        builder.Services.AddTransient<PersonaFormViewModel>();
        builder.Services.AddTransient<PendientesViewModel>();
        builder.Services.AddTransient<ResumenViewModel>();
        builder.Services.AddTransient<MapaViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<PersonasListPage>();
        builder.Services.AddTransient<PersonaDetailPage>();
        builder.Services.AddTransient<PersonaFormPage>();
        builder.Services.AddTransient<PendientesPage>();
        builder.Services.AddTransient<ResumenPage>();
        builder.Services.AddTransient<MapaPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
