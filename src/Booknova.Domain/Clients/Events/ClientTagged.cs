using Booknova.SharedKernel;

namespace Booknova.Domain.Clients.Events;

public sealed record ClientTagged(Guid ClientId, Guid TenantId, string Tag) : DomainEvent;
