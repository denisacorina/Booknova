namespace Booknova.SharedUI.Services;

public interface IPushNotificationService
{
    Task<string?> GetDeviceTokenAsync();
    Task RegisterAsync(string deviceToken);
    Task UnregisterAsync();
}

public sealed class NullPushNotificationService : IPushNotificationService
{
    public Task<string?> GetDeviceTokenAsync() => Task.FromResult<string?>(null);
    public Task RegisterAsync(string deviceToken) => Task.CompletedTask;
    public Task UnregisterAsync() => Task.CompletedTask;
}
