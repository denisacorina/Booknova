using Booknova.SharedKernel;

namespace Booknova.Domain.AdvancedBooking;

public class QueueEntry : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public int Position { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public bool Served { get; private set; }

    protected QueueEntry() { }

    public QueueEntry(Guid tenantId, Guid salonId, Guid clientId, Guid? serviceId, int position)
        : base(tenantId)
    {
        SalonId = salonId;
        ClientId = clientId;
        ServiceId = serviceId;
        Position = position;
        JoinedAt = DateTime.UtcNow;
    }

    public void MarkServed()
    {
        Served = true;
        SetUpdatedAt();
    }

    public void SetPosition(int position)
    {
        Position = position;
        SetUpdatedAt();
    }
}
