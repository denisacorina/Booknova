using Booknova.SharedKernel;

namespace Booknova.Domain.Services.Events;

public sealed record ServiceCreated(Guid ServiceId, Guid TenantId, Guid SalonId, string Name) : DomainEvent;
