namespace Booknova.Application.Identity.DTOs;

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    Guid UserId,
    Guid TenantId,
    string Email,
    string FullName,
    IList<string> Roles);
