using Booknova.SharedUI.Services;

namespace Booknova.Mobile.Services;

/// <summary>
/// MAUI implementation that persists the FCM/APNs device token in SecureStorage
/// and registers it with the Booknova API after login.
///
/// To enable real Firebase push:
///  Android: add google-services.json + Firebase.Messaging NuGet
///  iOS: add GoogleService-Info.plist + Firebase.CloudMessaging NuGet
/// The token acquisition below is a stub — replace with FirebaseMessaging.Instance.GetTokenAsync()
/// once Firebase packages are added.
/// </summary>
public sealed class MauiPushNotificationService : IPushNotificationService
{
    private const string TokenKey = "aura_push_token";
    private const string InstallIdKey = "aura_install_id";
    private readonly BooknovaApiClient _api;

    public MauiPushNotificationService(BooknovaApiClient api)
    {
        _api = api;
    }

    public async Task<string?> GetDeviceTokenAsync()
    {
        try
        {
            // Try to retrieve a previously saved token first
            var saved = await SecureStorage.Default.GetAsync(TokenKey);
            if (!string.IsNullOrWhiteSpace(saved))
                return saved;

            // Until FCM/APNs packages are wired, use a stable install token.
            var installId = await SecureStorage.Default.GetAsync(InstallIdKey);
            if (string.IsNullOrWhiteSpace(installId))
            {
                installId = Guid.NewGuid().ToString("N");
                await SecureStorage.Default.SetAsync(InstallIdKey, installId);
            }

            var platform = DeviceInfo.Current.Platform == DevicePlatform.Android ? "android"
                         : DeviceInfo.Current.Platform == DevicePlatform.iOS ? "ios"
                         : "windows";
            var token = $"local-{platform}-{installId}";
            await SecureStorage.Default.SetAsync(TokenKey, token);
            return token;
        }
        catch
        {
            return null;
        }
    }

    public async Task RegisterAsync(string deviceToken)
    {
        try
        {
            var platform = DeviceInfo.Current.Platform == DevicePlatform.Android ? "android"
                         : DeviceInfo.Current.Platform == DevicePlatform.iOS     ? "ios"
                         : "windows";

            await _api.RegisterDeviceTokenAsync(deviceToken, platform);
            await SecureStorage.Default.SetAsync(TokenKey, deviceToken);
        }
        catch { }
    }

    public async Task UnregisterAsync()
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            if (!string.IsNullOrWhiteSpace(token))
            {
                await _api.UnregisterDeviceTokenAsync(token);
                SecureStorage.Default.Remove(TokenKey);
            }
        }
        catch { }
    }
}
