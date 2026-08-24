using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Identity;

public sealed record TenantCreatedV1(
    Guid TenantId,
    string Name,
    string Slug) : IIntegrationEvent;
