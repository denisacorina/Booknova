using Booknova.Infrastructure;
using Booknova.Worker.Jobs;
using Hangfire;
using Hangfire.PostgreSql;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.Services.AddSerilog((ctx, lc) => lc
        .WriteTo.Console()
        .ReadFrom.Configuration(builder.Configuration));

    // Infrastructure: EF Core, Redis, repositories
    builder.Services.AddInfrastructure(builder.Configuration);

    // Hangfire
    var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection not configured");

    builder.Services.AddHangfire(cfg => cfg
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connStr)));

    builder.Services.AddHangfireServer(options =>
        options.WorkerCount = 4);

    // Register job classes for DI
    builder.Services.AddScoped<BookingReminderJob>();
    builder.Services.AddScoped<NoShowMarkingJob>();
    builder.Services.AddScoped<HoldCleanupJob>();
    builder.Services.AddScoped<DailyReportJob>();

    var host = builder.Build();

    // Register recurring jobs
    using (var scope = host.Services.CreateScope())
    {
        var manager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

        manager.AddOrUpdate<BookingReminderJob>(
            "booking-reminders",
            job => job.RunAsync(CancellationToken.None),
            "*/5 * * * *");         // every 5 minutes

        manager.AddOrUpdate<NoShowMarkingJob>(
            "no-show-marking",
            job => job.RunAsync(CancellationToken.None),
            "*/15 * * * *");        // every 15 minutes

        manager.AddOrUpdate<HoldCleanupJob>(
            "hold-cleanup",
            job => job.RunAsync(CancellationToken.None),
            "*/5 * * * *");         // every 5 minutes

        manager.AddOrUpdate<DailyReportJob>(
            "daily-report",
            job => job.RunAsync(CancellationToken.None),
            "55 23 * * *");         // daily at 23:55 UTC
    }

    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
