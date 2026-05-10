using Booknova.SharedKernel;

namespace Booknova.Domain.Identity.Events;

public sealed record UserRegistered(Guid UserId, string Email, string FullName) : DomainEvent;
