using Ardalis.Result;
using Booknova.Application.Identity.DTOs;
using MediatR;

namespace Booknova.Application.Identity.Commands.ExternalLogin;

public sealed record ExternalLoginCommand(
    string Provider,
    string ProviderUserId,
    string Email,
    string? FirstName,
    string? LastName) : IRequest<Result<TokenResponse>>;
