using Booknova.SharedKernel;

namespace Booknova.Domain.AdvancedBooking;

public class FamilyMember : TenantAggregateRoot
{
    public Guid ClientId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Relation { get; private set; } = string.Empty;

    protected FamilyMember() { }

    public FamilyMember(Guid tenantId, Guid clientId, string name, string relation)
        : base(tenantId)
    {
        ClientId = clientId;
        Name = name;
        Relation = relation;
    }
}
