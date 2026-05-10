namespace Booknova.SharedKernel;

public abstract class AggregateRoot : BaseEntity, IAggregateRoot { }

public abstract class TenantAggregateRoot : TenantEntity, IAggregateRoot
{
    protected TenantAggregateRoot() { }
    protected TenantAggregateRoot(Guid tenantId) : base(tenantId) { }
}
