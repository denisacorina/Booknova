using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Identity;
using Booknova.Infrastructure.Persistence;
using Booknova.Infrastructure.Persistence.Repositories;
using Booknova.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Booknova.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddIdentity<AppUser, AppRole>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        services.AddStackExchangeRedisCache(options =>
            options.Configuration = configuration.GetConnectionString("Redis"));

        var redisConnectionString = configuration.GetConnectionString("Redis") ?? "127.0.0.1:6379";
        var redisMultiplexer = ConnectionMultiplexer.Connect(redisConnectionString);
        
        services.AddDataProtection()
            .SetApplicationName("Booknova")
            .PersistKeysToStackExchangeRedis(redisMultiplexer, "DataProtection-Keys");

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ITokenService, JwtTokenService>();

        services.AddScoped<IBookingNotificationService, EmailNotificationService>();
        services.AddScoped<IReportNotificationService, EmailNotificationService>();

        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingJobRepository, BookingRepository>();
        services.AddScoped<ITemporaryHoldRepository, TemporaryHoldRepository>();
        services.AddScoped<ISalonRepository, SalonRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IServiceCategoryRepository, ServiceCategoryRepository>();
        services.AddScoped<IRepository<Domain.Services.Service>>(sp =>
            sp.GetRequiredService<IServiceRepository>());
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        return services;
    }
}
