using System.Text;
using System.Threading.RateLimiting;
using Booknova.Application;
using Booknova.Application.Common.Behaviors;
using Booknova.Infrastructure;
using Booknova.Infrastructure.Persistence;
using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using MediatR;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Booknova.Api.Endpoints;
using Booknova.Api.HealthChecks;
using Booknova.Api.Hubs;
using Booknova.Api.Middleware;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Identity;
using Booknova.Api.Auth;
using Booknova.Api.Services;
using Booknova.Application.Common.Settings;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341")
    .ReadFrom.Configuration(ctx.Configuration));

// Infrastructure (EF Core, Identity, Redis, repositories, services)
builder.Services.AddInfrastructure(builder.Configuration);

// MediatR + Validation pipeline
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Booknova.Application.AssemblyMarker).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(typeof(Booknova.Application.AssemblyMarker).Assembly);
builder.Services.Configure<BookingSettings>(builder.Configuration.GetSection(BookingSettings.SectionName));

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured");

var authenticationBuilder = builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddCookie("External", options =>
    {
        options.Cookie.Name = "booknova.external";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        options.SlidingExpiration = false;
    })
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

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authenticationBuilder.AddGoogle(options =>
    {
        options.SignInScheme = "External";
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
    });
}

var appleClientId = builder.Configuration["Authentication:Apple:ClientId"];
var appleClientSecret = builder.Configuration["Authentication:Apple:ClientSecret"];
if (!string.IsNullOrWhiteSpace(appleClientId) && !string.IsNullOrWhiteSpace(appleClientSecret))
{
    authenticationBuilder.AddOpenIdConnect("Apple", options =>
    {
        options.SignInScheme = "External";
        options.Authority = "https://appleid.apple.com";
        options.ClientId = appleClientId;
        options.ClientSecret = appleClientSecret;
        options.CallbackPath = "/signin-apple";
        options.ResponseType = "code";
        options.ResponseMode = "form_post";
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("email");
        options.Scope.Add("name");
        options.TokenValidationParameters.NameClaimType = "name";
    });
}

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminPolicy", p => p.RequireRole(
        AppRole.Names.SuperAdmin,
        AppRole.Names.TenantAdmin,
        AppRole.Names.SalonManager));

    options.AddPolicy("SuperAdminPolicy", p => p.RequireRole(AppRole.Names.SuperAdmin));
});

// Hangfire dashboard (read-only view of jobs; server runs in Booknova.Worker)
var hangfireConnStr = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddHangfire(cfg => cfg
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(hangfireConnStr)));

// SignalR
builder.Services.AddSignalR();
builder.Services.AddScoped<IBookingHubNotifier, BookingHubNotifier>();
builder.Services.AddSingleton<BookingReminderSchedulerService>();
builder.Services.AddSingleton<IBookingReminderScheduler>(sp => sp.GetRequiredService<BookingReminderSchedulerService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<BookingReminderSchedulerService>());

// CORS
builder.Services.AddCors(options =>
    options.AddPolicy("Default", policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
            ?? ["http://localhost:5173", "http://localhost:7000"])
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

// Health checks
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"])
    .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));

    options.AddPolicy("api", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));
});

// Exception handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient("BookingServiceProxy", client =>
    client.BaseAddress = new Uri(builder.Configuration["BookingService:BaseUrl"] ?? "http://localhost:5105"));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Booknova API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            []
        }
    });
});

var app = builder.Build();

// Apply migrations and seed on startup
await DbSeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseCors("Default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantMiddleware>();
app.UseMiddleware<BookingServiceProxyMiddleware>();

// Health endpoints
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

// Map all endpoint groups
app.MapAuthEndpoints();
app.MapBookingEndpoints();
app.MapSalonEndpoints();
app.MapEmployeeEndpoints();
app.MapServiceEndpoints();
app.MapClientEndpoints();
app.MapReportEndpoints();
app.MapBlockedSlotEndpoints();
app.MapMarketplaceEndpoints();
app.MapWhiteLabelEndpoints();
app.MapReviewEndpoints();
app.MapAdvancedBookingEndpoints();
app.MapLoyaltyEndpoints();
app.MapAdminEndpoints();
app.MapNotificationEndpoints();
app.MapImportMigrationEndpoints();
app.MapPackageEndpoints();
app.MapAcademyEndpoints();
app.MapSubscriptionEndpoints();
app.MapBillingEndpoints();
app.MapCampaignEndpoints();
app.MapAuditLogEndpoints();
app.MapBookingProjectionEndpoints();
app.MapBookingIntegrationEventEndpoints();
app.MapHub<BookingHub>("/hubs/bookings");

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    DashboardTitle = "Booknova Jobs",
    Authorization = [new HangfireDashboardAuthorizationFilter(app.Configuration)]
});

app.Run();

static Task WriteHealthResponse(HttpContext ctx, HealthReport report)
{
    ctx.Response.ContentType = "application/json";
    var result = new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(e => new
        {
            name = e.Key,
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
            duration = e.Value.Duration.TotalMilliseconds
        })
    };
    return ctx.Response.WriteAsJsonAsync(result);
}
