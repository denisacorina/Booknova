using Booknova.SharedKernel;

namespace Booknova.Domain.Identity.Events;

public sealed record UserLoggedIn(Guid UserId, DateTime At) : DomainEvent;
