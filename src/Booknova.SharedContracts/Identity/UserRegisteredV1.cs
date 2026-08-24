using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Identity;

public sealed record UserRegisteredV1(
    Guid UserId,
    Guid TenantId,
    string Email,
    string FullName) : IIntegrationEvent;
