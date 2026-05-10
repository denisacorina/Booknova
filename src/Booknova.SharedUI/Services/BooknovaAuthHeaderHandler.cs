using System.Net.Http.Headers;

namespace Booknova.SharedUI.Services;

public sealed class BooknovaAuthHeaderHandler(IAuthStateService authState) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authState.AccessToken))
            await authState.InitializeAsync();

        // Proactively refresh if access token expires within the next 2 minutes
        if (authState.IsAuthenticated
            && authState.ExpiresAt.HasValue
            && authState.ExpiresAt.Value <= DateTime.UtcNow.AddMinutes(2)
            && !string.IsNullOrWhiteSpace(authState.RefreshToken))
        {
            await authState.RefreshAsync();
        }

        if (!string.IsNullOrWhiteSpace(authState.AccessToken))
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", authState.AccessToken);

        if (authState.TenantId.HasValue)
            request.Headers.TryAddWithoutValidation("X-Tenant-Id", authState.TenantId.Value.ToString());

        return await base.SendAsync(request, cancellationToken);
    }
}
