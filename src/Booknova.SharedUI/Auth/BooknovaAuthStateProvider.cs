using System.Security.Claims;
using Booknova.SharedUI.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace Booknova.SharedUI.Auth;

public class BooknovaAuthStateProvider(IAuthStateService authState) : AuthenticationStateProvider
{
    private static readonly Task<AuthenticationState> _anonymous =
        Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        await authState.InitializeAsync();
        var user = authState.User;
        if (user?.Identity?.IsAuthenticated != true)
            return await _anonymous;

        return new AuthenticationState(user);
    }

    public void NotifyAuthStateChanged() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
