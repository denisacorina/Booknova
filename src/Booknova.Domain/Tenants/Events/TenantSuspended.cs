using Booknova.SharedKernel;

namespace Booknova.Domain.Tenants.Events;

public sealed record TenantSuspended(Guid TenantId, string Reason) : DomainEvent;
