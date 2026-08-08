using Booknova.Mobile.Services;
using Booknova.SharedUI;
using Booknova.SharedUI.Services;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace Booknova.Mobile;

public static class MauiProgram
{
    // Override in production via environment-specific config or a build property.
    private const string ApiBaseUrl = "http://localhost:5104";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddMudServices();
        builder.Services.AddSharedUIServices(ApiBaseUrl);

        // Mobile-specific services
        builder.Services.AddSingleton<IPushNotificationService, MauiPushNotificationService>();
        builder.Services.AddSingleton<BiometricAuthService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
