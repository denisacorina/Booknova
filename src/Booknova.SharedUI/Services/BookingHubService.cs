using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;

namespace Booknova.SharedUI.Services;

public sealed class BookingHubService : IAsyncDisposable
{
    private HubConnection? _connection;
    private readonly string _hubUrl;

    public event Action<Guid>? OnBookingCreated;
    public event Action<Guid>? OnBookingCancelled;
    public event Action<Guid>? OnBookingRescheduled;
    public event Action<Guid, string>? OnBookingStatusChanged;
    public event Action<Guid>? OnQueueUpdated;
    public event Action? OnReconnecting;
    public event Action? OnReconnected;

    public BookingHubService(IConfiguration configuration)
    {
        _hubUrl = (configuration["ApiBaseUrl"] ?? "https://localhost:7001").TrimEnd('/') + "/hubs/bookings";
    }

    public HubConnectionState State => _connection?.State ?? HubConnectionState.Disconnected;

    public async Task StartAsync(string accessToken, string tenantId, CancellationToken ct = default)
    {
        if (_connection?.State == HubConnectionState.Connected) return;

        _connection = new HubConnectionBuilder()
            .WithUrl(_hubUrl, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<Guid>("BookingCreated", id => OnBookingCreated?.Invoke(id));
        _connection.On<Guid>("BookingCancelled", id => OnBookingCancelled?.Invoke(id));
        _connection.On<Guid>("BookingRescheduled", id => OnBookingRescheduled?.Invoke(id));
        _connection.On<BookingStatusChangedPayload>("BookingStatusChanged", payload =>
            OnBookingStatusChanged?.Invoke(payload.BookingId, payload.NewStatus));
        _connection.On<Guid>("QueueUpdated", salonId => OnQueueUpdated?.Invoke(salonId));

        _connection.Reconnecting  += _ => { OnReconnecting?.Invoke(); return Task.CompletedTask; };
        _connection.Reconnected   += _ => { OnReconnected?.Invoke();  return Task.CompletedTask; };

        await _connection.StartAsync(ct);
        await _connection.InvokeAsync("JoinTenantGroup", tenantId, ct);
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_connection is not null)
            await _connection.StopAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }

    private record BookingStatusChangedPayload(Guid BookingId, string NewStatus);
}
