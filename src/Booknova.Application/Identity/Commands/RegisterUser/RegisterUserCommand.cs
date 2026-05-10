using Ardalis.Result;
using Booknova.Application.Identity.DTOs;
using MediatR;

namespace Booknova.Application.Identity.Commands.RegisterUser;

public sealed record RegisterUserCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string? BusinessName = null) : IRequest<Result<TokenResponse>>;
