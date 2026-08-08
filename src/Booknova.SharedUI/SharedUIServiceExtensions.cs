using Booknova.SharedUI.Auth;
using Booknova.SharedUI.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;

namespace Booknova.SharedUI;

public static class SharedUIServiceExtensions
{
    public static IServiceCollection AddSharedUIServices(this IServiceCollection services, string apiBaseUrl)
    {
        services.AddAuthorizationCore();

        services.AddHttpClient("BooknovaAuth", client =>
            client.BaseAddress = new Uri(apiBaseUrl));

        services.AddScoped<IAuthStateService>(sp =>
            new AuthStateService(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("BooknovaAuth"),
                sp.GetRequiredService<IJSRuntime>()));

        services.AddHttpClient<BooknovaApiClient>(client =>
            client.BaseAddress = new Uri(apiBaseUrl));

        services.AddScoped<BooknovaAuthStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp =>
            sp.GetRequiredService<BooknovaAuthStateProvider>());

        services.AddSingleton<BookingHubService>();

        // Default no-op push service; MAUI overrides with MauiPushNotificationService
        services.TryAddSingleton<IPushNotificationService, NullPushNotificationService>();

        return services;
    }
}
