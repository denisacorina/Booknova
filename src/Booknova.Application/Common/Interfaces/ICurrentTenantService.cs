namespace Booknova.Application.Common.Interfaces;

public interface ICurrentTenantService
{
    Guid? TenantId { get; }
    Guid GetTenantIdOrThrow();
}
