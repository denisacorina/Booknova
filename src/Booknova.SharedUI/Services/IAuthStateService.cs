using System.Security.Claims;

namespace Booknova.SharedUI.Services;

public interface IAuthStateService
{
    event Action OnChange;
    bool IsAuthenticated { get; }
    string? AccessToken { get; }
    string? RefreshToken { get; }
    DateTime? ExpiresAt { get; }
    Guid? TenantId { get; }
    ClaimsPrincipal? User { get; }

    Task<AuthResult> LoginAsync(string email, string password);
    Task<AuthResult> SignInWithTokenAsync(string accessToken);
    Task<AuthResult> RegisterAsync(
        string firstName,
        string lastName,
        string email,
        string password,
        string? businessName = null);
    Task<AuthResult> RefreshAsync();
    Task LogoutAsync();
    Task InitializeAsync();
}

public record AuthResult(bool Succeeded, string? Error = null);
