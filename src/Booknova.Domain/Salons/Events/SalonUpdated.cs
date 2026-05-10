using Booknova.SharedKernel;

namespace Booknova.Domain.Salons.Events;

public sealed record SalonUpdated(Guid SalonId, Guid TenantId) : DomainEvent;
