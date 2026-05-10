using Booknova.SharedKernel;

namespace Booknova.Domain.Salons.Events;

public sealed record SalonCreated(Guid SalonId, Guid TenantId, string Name) : DomainEvent;
