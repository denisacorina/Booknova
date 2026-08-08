using Booknova.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Booknova.Infrastructure.Persistence;

// Used only by EF Core migration tools — never at runtime.
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=booknova;Username=booknova;Password=booknova_dev")
            .Options;

        return new AppDbContext(options, new NullTenantService(), new NullPublisher());
    }

    private sealed class NullTenantService : ICurrentTenantService
    {
        public Guid? TenantId => Guid.Empty;
        public Guid GetTenantIdOrThrow() => Guid.Empty;
    }

    private sealed class NullPublisher : IPublisher
    {
        public Task Publish(object notification, CancellationToken ct = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken ct = default)
            where TNotification : INotification => Task.CompletedTask;
    }
}
