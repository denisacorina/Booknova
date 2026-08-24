using Booknova.BookingService.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Integration;

public interface IIntegrationEventPublisher
{
    Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken);
}

public sealed class LoggingIntegrationEventPublisher(ILogger<LoggingIntegrationEventPublisher> logger)
    : IIntegrationEventPublisher
{
    public Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken)
    {
        logger.LogInformation("Development event published: {EventType} {Payload}", eventType, payload);
        return Task.CompletedTask;
    }
}

public sealed class HttpIntegrationEventPublisher(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IIntegrationEventPublisher
{
    public async Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken)
    {
        var endpoint = configuration["Outbox:HttpEndpoint"]
            ?? throw new InvalidOperationException("Outbox:HttpEndpoint is not configured.");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Booknova-Internal-Key", configuration["InternalApi:Key"]);
        request.Headers.Add("X-Booknova-Event-Type", eventType);
        var response = await httpClientFactory.CreateClient(nameof(HttpIntegrationEventPublisher))
            .SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public sealed class OutboxDispatcher(IServiceScopeFactory scopeFactory, ILogger<OutboxDispatcher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Booking outbox dispatch failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task DispatchBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IIntegrationEventPublisher>();
        var messages = await db.OutboxMessages
            .Where(message => message.PublishedAtUtc == null && message.Attempts < 10)
            .OrderBy(message => message.OccurredAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await publisher.PublishAsync(message.EventType, message.Payload, cancellationToken);
                message.PublishedAtUtc = DateTime.UtcNow;
                message.LastError = null;
            }
            catch (Exception exception)
            {
                message.Attempts++;
                message.LastError = exception.Message[..Math.Min(exception.Message.Length, 2000)];
                logger.LogWarning(exception, "Failed to publish outbox event {EventId}.", message.Id);
            }
        }

        if (messages.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
