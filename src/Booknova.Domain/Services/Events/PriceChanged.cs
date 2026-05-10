using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Services.Events;

public sealed record PriceChanged(
    Guid ServiceId, Guid TenantId,
    Money OldPrice, Money NewPrice) : DomainEvent;
