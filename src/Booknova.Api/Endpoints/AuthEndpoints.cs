using Ardalis.Result;
using System.Security.Claims;
using System.Text;
using Booknova.Application.Identity.Commands.Login;
using Booknova.Application.Identity.Commands.ExternalLogin;
using Booknova.Application.Identity.Commands.RegisterUser;
using Booknova.Application.Identity.Commands.RefreshTokens;
using Booknova.Application.Identity.Commands.ForgotPassword;
using Booknova.Application.Identity.Commands.ResetPassword;
using Booknova.Application.Identity.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using HttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Booknova.Api.Endpoints;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth").RequireRateLimiting("auth");

        group.MapPost("/register", async (RegisterUserCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.ToHttpResult();
        })
        .WithName("Register")
        .AllowAnonymous();

        group.MapPost("/login", async (LoginCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.ToHttpResult();
        })
        .WithName("Login")
        .AllowAnonymous();

        group.MapPost("/refresh", async (RefreshTokenCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.ToHttpResult();
        })
        .WithName("RefreshToken")
        .AllowAnonymous();

        group.MapGet("/external/{provider}", (
            string provider,
            [FromQuery] string? returnUrl,
            IConfiguration configuration) =>
        {
            var scheme = GetExternalScheme(provider);
            if (scheme is null)
                return Results.BadRequest(new ProblemDetails { Title = "Unsupported provider" });

            if (!IsProviderConfigured(provider, configuration))
                return Results.BadRequest(new ProblemDetails
                {
                    Title = "Provider not configured",
                    Detail = $"Configure Authentication:{provider}:ClientId and Authentication:{provider}:ClientSecret."
                });

            var callback = $"/api/auth/external/callback?provider={Uri.EscapeDataString(provider)}";
            if (!string.IsNullOrWhiteSpace(returnUrl))
                callback += $"&returnUrl={Uri.EscapeDataString(returnUrl)}";

            var properties = new AuthenticationProperties { RedirectUri = callback };
            return Results.Challenge(properties, [scheme]);
        })
        .WithName("ExternalLogin")
        .AllowAnonymous();

        group.MapGet("/external/callback", async (
            [FromQuery] string provider,
            [FromQuery] string? returnUrl,
            HttpContext context,
            ISender sender,
            IConfiguration configuration) =>
        {
            var scheme = GetExternalScheme(provider);
            if (scheme is null)
                return Results.BadRequest(new ProblemDetails { Title = "Unsupported provider" });

            var authenticateResult = await context.AuthenticateAsync("External");
            if (!authenticateResult.Succeeded || authenticateResult.Principal is null)
                return Results.BadRequest(new ProblemDetails { Title = "External login failed" });

            var principal = authenticateResult.Principal;
            var providerUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");
            var email = principal.FindFirstValue(ClaimTypes.Email)
                ?? principal.FindFirstValue("email");

            if (string.IsNullOrWhiteSpace(providerUserId) || string.IsNullOrWhiteSpace(email))
                return Results.BadRequest(new ProblemDetails
                {
                    Title = "External login missing required profile data",
                    Detail = "The provider did not return an email or stable user identifier."
                });

            var firstName = principal.FindFirstValue(ClaimTypes.GivenName)
                ?? principal.FindFirstValue("given_name");
            var lastName = principal.FindFirstValue(ClaimTypes.Surname)
                ?? principal.FindFirstValue("family_name");

            var result = await sender.Send(new ExternalLoginCommand(
                NormalizeProvider(provider),
                providerUserId,
                email,
                firstName,
                lastName));

            await context.SignOutAsync("External");

            if (result.Status != ResultStatus.Ok)
                return result.ToHttpResult();

            var redirectBase = ResolveExternalRedirectUrl(returnUrl, configuration);
            var fragment = BuildTokenFragment(result.Value);
            return Results.Redirect($"{redirectBase}#{fragment}");
        })
        .WithName("ExternalLoginCallback")
        .AllowAnonymous();

        group.MapPost("/forgot-password", async (ForgotPasswordRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ForgotPasswordCommand(request.Email), ct);
            return Results.NoContent();
        })
        .WithName("ForgotPassword")
        .AllowAnonymous();

        group.MapPost("/reset-password", async (ResetPasswordRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ResetPasswordCommand(request.Email, request.Token, request.NewPassword), ct);
            return result.ToHttpResult();
        })
        .WithName("ResetPassword")
        .AllowAnonymous();

        group.MapPatch("/me", async (
            UpdateProfileRequest request,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? principal.FindFirstValue("sub");
            if (userId is null || !Guid.TryParse(userId, out var id))
                return Results.Unauthorized();

            var result = await sender.Send(
                new Booknova.Application.Identity.Commands.UpdateProfile.UpdateProfileCommand(id, request.FirstName, request.LastName), ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization()
        .WithName("UpdateProfile");

        return app;
    }

    private record UpdateProfileRequest(string FirstName, string LastName);
    private record ForgotPasswordRequest(string Email);
    private record ResetPasswordRequest(string Email, string Token, string NewPassword);

    private static string? GetExternalScheme(string provider) =>
        NormalizeProvider(provider) switch
        {
            "Google" => GoogleDefaults.AuthenticationScheme,
            "Apple" => "Apple",
            _ => null
        };

    private static string NormalizeProvider(string provider) =>
        provider.Trim().ToLowerInvariant() switch
        {
            "google" => "Google",
            "apple" => "Apple",
            _ => provider
        };

    private static bool IsProviderConfigured(string provider, IConfiguration configuration)
    {
        var normalized = NormalizeProvider(provider);
        return !string.IsNullOrWhiteSpace(configuration[$"Authentication:{normalized}:ClientId"])
            && !string.IsNullOrWhiteSpace(configuration[$"Authentication:{normalized}:ClientSecret"]);
    }

    private static string ResolveExternalRedirectUrl(string? returnUrl, IConfiguration configuration)
    {
        var configured = configuration["Authentication:ExternalLoginRedirectUrl"]
            ?? "https://localhost:7279/external-login";

        if (string.IsNullOrWhiteSpace(returnUrl))
            return configured;

        var allowedOrigin = new Uri(configured).GetLeftPart(UriPartial.Authority);
        return Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri)
            && uri.GetLeftPart(UriPartial.Authority) == allowedOrigin
            ? returnUrl
            : configured;
    }

    private static string BuildTokenFragment(TokenResponse token)
    {
        var values = new Dictionary<string, string>
        {
            ["access_token"] = token.AccessToken,
            ["expires_at"] = token.ExpiresAt.ToString("O"),
            ["tenant_id"] = token.TenantId.ToString(),
            ["email"] = token.Email
        };

        return string.Join("&", values.Select(kvp =>
            $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
    }
}

public static class ResultExtensions
{
    public static HttpResult ToHttpResult<T>(this Result<T> result) => result.Status switch
    {
        ResultStatus.Ok => Results.Ok(result.Value),
        ResultStatus.NotFound => Results.NotFound(new ProblemDetails { Title = "Not Found", Detail = string.Join(", ", result.Errors) }),
        ResultStatus.Unauthorized => Results.Unauthorized(),
        ResultStatus.Forbidden => Results.Forbid(),
        ResultStatus.Invalid => Results.BadRequest(new ProblemDetails { Title = "Validation Error", Detail = string.Join(", ", result.ValidationErrors.Select(e => e.ErrorMessage)) }),
        ResultStatus.Conflict => Results.Conflict(new ProblemDetails { Title = "Conflict", Detail = string.Join(", ", result.Errors) }),
        _ => Results.BadRequest(new ProblemDetails { Title = "Error", Detail = string.Join(", ", result.Errors) })
    };

    public static HttpResult ToHttpResult(this Result result) => result.Status switch
    {
        ResultStatus.Ok => Results.NoContent(),
        ResultStatus.NotFound => Results.NotFound(new ProblemDetails { Title = "Not Found", Detail = string.Join(", ", result.Errors) }),
        ResultStatus.Unauthorized => Results.Unauthorized(),
        ResultStatus.Invalid => Results.BadRequest(new ProblemDetails { Title = "Validation Error", Detail = string.Join(", ", result.ValidationErrors.Select(e => e.ErrorMessage)) }),
        _ => Results.BadRequest(new ProblemDetails { Title = "Error", Detail = string.Join(", ", result.Errors) })
    };
}
