using Booknova.SharedKernel;

namespace Booknova.Domain.Tenants.Events;

public sealed record TenantCreated(Guid TenantId, string Name, string Slug) : DomainEvent;
