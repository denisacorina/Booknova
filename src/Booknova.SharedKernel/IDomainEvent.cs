using MediatR;

namespace Booknova.SharedKernel;

public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}
