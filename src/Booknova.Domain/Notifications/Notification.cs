using Booknova.SharedKernel;

namespace Booknova.Domain.Notifications;

public class Notification : TenantAggregateRoot
{
    public Guid ClientId { get; private set; }
    public string Type { get; private set; } = null!;      // "booking", "loyalty", "cancellation", "system", "reminder"
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public bool IsRead { get; private set; }

    protected Notification() { }

    public Notification(Guid tenantId, Guid clientId, string type, string title, string body)
        : base(tenantId)
    {
        ClientId = clientId;
        Type = type;
        Title = title;
        Body = body;
        IsRead = false;
    }

    public void MarkRead()
    {
        IsRead = true;
        SetUpdatedAt();
    }
}
