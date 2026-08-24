using System.Text;
using Booknova.BookingService.Application;
using Booknova.BookingService.Endpoints;
using Booknova.BookingService.HealthChecks;
using Booknova.BookingService.Integration;
using Booknova.BookingService.Middleware;
using Booknova.BookingService.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BookingDatabase");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:BookingDatabase is not configured.");

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<BookingDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<BookingOptions>(builder.Configuration.GetSection(BookingOptions.SectionName));
builder.Services.AddScoped<CurrentRequestContext>();
builder.Services.AddScoped<OutboxWriter>();
builder.Services.AddScoped<BookingCommandService>();
builder.Services.AddScoped<BookingQueryService>();
builder.Services.AddScoped<ProjectionSnapshotImporter>();
builder.Services.AddHttpClient(nameof(ProjectionSyncWorker));
builder.Services.AddHttpClient(nameof(HttpIntegrationEventPublisher));
if (builder.Configuration["Outbox:Transport"]?.Equals("http", StringComparison.OrdinalIgnoreCase) == true)
    builder.Services.AddScoped<IIntegrationEventPublisher, HttpIntegrationEventPublisher>();
else
    builder.Services.AddScoped<IIntegrationEventPublisher, LoggingIntegrationEventPublisher>();
if (builder.Configuration.GetValue("Outbox:DispatcherEnabled", true))
    builder.Services.AddHostedService<OutboxDispatcher>();
builder.Services.AddHostedService<ProjectionSyncWorker>();
builder.Services.AddHostedService<BookingAutomationWorker>();
builder.Services.AddHealthChecks()
    .AddCheck<BookingDatabaseHealthCheck>("booking-database", tags: ["ready"]);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "booknova-api",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "booknova-clients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
    options.AddPolicy("TenantMember", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim("tenant_id")));

var app = builder.Build();

if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = WriteHealthResponse
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponse
});

app.MapGet("/openapi/v1/swagger.json", (IWebHostEnvironment environment) =>
    Results.File(
        Path.Combine(environment.ContentRootPath, "openapi", "bookings-v1.json"),
        "application/json"))
    .AllowAnonymous();

app.MapBookingEndpoints();
app.MapProjectionEndpoints();

app.Run();

static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    return context.Response.WriteAsJsonAsync(new
    {
        service = "booking",
        status = report.Status.ToString(),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            durationMilliseconds = entry.Value.Duration.TotalMilliseconds
        })
    });
}

public partial class Program;
