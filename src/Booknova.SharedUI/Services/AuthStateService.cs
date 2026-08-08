using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.JSInterop;

namespace Booknova.SharedUI.Services;

public class AuthStateService(HttpClient http, IJSRuntime js) : IAuthStateService
{
    private const string AccessTokenKey  = "booknova_access_token";
    private const string RefreshTokenKey = "booknova_refresh_token";
    private const string ExpiresAtKey    = "booknova_expires_at";

    public event Action OnChange = delegate { };
    public bool IsAuthenticated  => User?.Identity?.IsAuthenticated == true;
    public string? AccessToken   { get; private set; }
    public string? RefreshToken  { get; private set; }
    public DateTime? ExpiresAt   { get; private set; }
    public Guid? TenantId        { get; private set; }
    public ClaimsPrincipal? User { get; private set; }

    public async Task InitializeAsync()
    {
        try
        {
            var token   = await js.InvokeAsync<string?>("booknova.getToken", AccessTokenKey);
            var refresh = await js.InvokeAsync<string?>("booknova.getToken", RefreshTokenKey);
            var expStr  = await js.InvokeAsync<string?>("booknova.getToken", ExpiresAtKey);

            if (!string.IsNullOrWhiteSpace(token))
            {
                SetUserFromToken(token);
                RefreshToken = refresh;
                if (DateTime.TryParse(expStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out var exp))
                    ExpiresAt = exp;

                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }
        catch
        {
            // JS not available during SSR prerender — silently skip
        }
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        try
        {
            var response = await http.PostAsJsonAsync("/api/auth/login", new { email, password });
            if (!response.IsSuccessStatusCode)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
                return new AuthResult(false, problem?.Detail ?? "Login failed");
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
            if (tokenResponse?.AccessToken is null)
                return new AuthResult(false, "Invalid response from server");

            await PersistAsync(tokenResponse);
            return new AuthResult(true);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public async Task<AuthResult> RegisterAsync(
        string firstName, string lastName, string email,
        string password, string? businessName = null)
    {
        try
        {
            var response = await http.PostAsJsonAsync("/api/auth/register",
                new { firstName, lastName, email, password, businessName });

            if (!response.IsSuccessStatusCode)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
                return new AuthResult(false, problem?.Detail ?? "Registration failed");
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
            if (tokenResponse?.AccessToken is null)
                return new AuthResult(false, "Invalid response from server");

            await PersistAsync(tokenResponse);
            return new AuthResult(true);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public async Task<AuthResult> SignInWithTokenAsync(string accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return new AuthResult(false, "Missing access token");

        SetUserFromToken(accessToken);
        try { await js.InvokeVoidAsync("booknova.setToken", AccessTokenKey, accessToken); } catch { }
        OnChange.Invoke();
        return new AuthResult(IsAuthenticated, IsAuthenticated ? null : "Invalid access token");
    }

    public async Task<AuthResult> RefreshAsync()
    {
        if (string.IsNullOrWhiteSpace(RefreshToken))
            return new AuthResult(false, "No refresh token available");

        try
        {
            var response = await http.PostAsJsonAsync("/api/auth/refresh",
                new { refreshToken = RefreshToken });

            if (!response.IsSuccessStatusCode)
                return new AuthResult(false, "Refresh failed");

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
            if (tokenResponse?.AccessToken is null)
                return new AuthResult(false, "Invalid refresh response");

            await PersistAsync(tokenResponse);
            return new AuthResult(true);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public async Task LogoutAsync()
    {
        AccessToken  = null;
        RefreshToken = null;
        ExpiresAt    = null;
        TenantId     = null;
        User = new ClaimsPrincipal(new ClaimsIdentity());

        try
        {
            await js.InvokeVoidAsync("booknova.removeToken", AccessTokenKey);
            await js.InvokeVoidAsync("booknova.removeToken", RefreshTokenKey);
            await js.InvokeVoidAsync("booknova.removeToken", ExpiresAtKey);
        }
        catch { }

        http.DefaultRequestHeaders.Authorization = null;
        OnChange.Invoke();
    }

    private async Task PersistAsync(TokenResponse tokenResponse)
    {
        SetUserFromToken(tokenResponse.AccessToken);
        RefreshToken = tokenResponse.RefreshToken;
        ExpiresAt    = tokenResponse.ExpiresAt;

        try
        {
            await js.InvokeVoidAsync("booknova.setToken", AccessTokenKey,  tokenResponse.AccessToken);
            await js.InvokeVoidAsync("booknova.setToken", RefreshTokenKey, tokenResponse.RefreshToken);
            await js.InvokeVoidAsync("booknova.setToken", ExpiresAtKey,    tokenResponse.ExpiresAt.ToString("O"));
        }
        catch { }

        http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenResponse.AccessToken);
        OnChange.Invoke();
    }

    private void SetUserFromToken(string token)
    {
        AccessToken = token;
        var handler = new JwtSecurityTokenHandler();
        try
        {
            var jwt      = handler.ReadJwtToken(token);
            var identity = new ClaimsIdentity(jwt.Claims, "jwt", ClaimTypes.Name, ClaimTypes.Role);
            User     = new ClaimsPrincipal(identity);
            TenantId = Guid.TryParse(jwt.Claims.FirstOrDefault(c => c.Type == "tenant_id")?.Value, out var tid)
                ? tid : null;
            http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }
        catch
        {
            TenantId = null;
            User = new ClaimsPrincipal(new ClaimsIdentity());
        }
    }

    private record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt,
                                  Guid UserId, Guid TenantId, string Email, string FullName, IList<string> Roles);

    private record ProblemResponse(string? Title, string? Detail);
}
