using Booknova.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Booknova.Infrastructure.Services;

public class CurrentTenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    public Guid? TenantId
    {
        get
        {
            var context = httpContextAccessor.HttpContext;
            var header = context?.Request.Headers["X-Tenant-Id"].FirstOrDefault();

            if (Guid.TryParse(header, out var headerTenantId))
                return headerTenantId;

            var claim = context?.User.FindFirst("tenant_id")?.Value;
            return Guid.TryParse(claim, out var claimTenantId) ? claimTenantId : null;
        }
    }

    public Guid GetTenantIdOrThrow() =>
        TenantId ?? throw new UnauthorizedAccessException("X-Tenant-Id header is missing or invalid");
}
