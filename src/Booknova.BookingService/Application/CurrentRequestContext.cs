using System.Security.Claims;

namespace Booknova.BookingService.Application;

public sealed class CurrentRequestContext(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal User => accessor.HttpContext?.User
        ?? throw new InvalidOperationException("No active HTTP request.");

    public Guid TenantId => ParseRequiredGuidClaim("tenant_id");

    public Guid? UserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");
            return Guid.TryParse(value, out var userId) ? userId : null;
        }
    }

    public IReadOnlyCollection<string> Roles => User.FindAll(ClaimTypes.Role)
        .Select(claim => claim.Value)
        .ToArray();

    public string CorrelationId => accessor.HttpContext?.TraceIdentifier
        ?? Guid.NewGuid().ToString("N");

    private Guid ParseRequiredGuidClaim(string claimType)
    {
        var value = User.FindFirstValue(claimType);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAccessException($"Required claim '{claimType}' is missing or invalid.");
    }
}
