using Booknova.SharedKernel;

namespace Booknova.Domain.Clients.Events;

public sealed record ClientCreated(Guid ClientId, Guid TenantId, string FirstName, string LastName) : DomainEvent;
