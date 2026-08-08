using Booknova.SharedKernel;

namespace Booknova.Domain.Admin;

public class TenantModeration : BaseEntity
{
    public Guid TenantId { get; private set; }
    public bool IsSuspended { get; private set; }
    public string? Reason { get; private set; }

    protected TenantModeration() { }

    public TenantModeration(Guid tenantId, bool isSuspended, string? reason)
    {
        TenantId = tenantId;
        IsSuspended = isSuspended;
        Reason = reason;
    }

    public void Update(bool isSuspended, string? reason)
    {
        IsSuspended = isSuspended;
        Reason = reason;
        SetUpdatedAt();
    }
}
