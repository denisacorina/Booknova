using System.Net.Http.Json;
using System.Text.Json;
using Booknova.BookingService.Endpoints;

namespace Booknova.BookingService.Integration;

public sealed class ProjectionSyncOptions
{
    public const string SectionName = "ProjectionSync";
    public bool Enabled { get; set; }
    public string SourceUrl { get; set; } = "http://localhost:5104";
    public int IntervalSeconds { get; set; } = 60;
}

public sealed class ProjectionSyncWorker(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ProjectionSyncWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = configuration.GetSection(ProjectionSyncOptions.SectionName).Get<ProjectionSyncOptions>() ?? new ProjectionSyncOptions();
        if (!options.Enabled)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(options.SourceUrl), "/internal/booking-projections"));
                request.Headers.Add("X-Booknova-Internal-Key", configuration["InternalApi:Key"]);
                var client = httpClientFactory.CreateClient(nameof(ProjectionSyncWorker));
                using var response = await client.SendAsync(request, stoppingToken);
                response.EnsureSuccessStatusCode();
                var snapshots = await response.Content.ReadFromJsonAsync<List<ProjectionSnapshot>>(JsonOptions, stoppingToken) ?? [];
                foreach (var snapshot in snapshots)
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ProjectionSnapshotImporter>().ImportAsync(snapshot, stoppingToken);
                }
                logger.LogInformation("Synchronized {SnapshotCount} Booking projection snapshots.", snapshots.Count);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Booking projection synchronization failed; existing projections remain active.");
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Max(10, options.IntervalSeconds)), stoppingToken);
        }
    }
}
