using Ardalis.Result;
using Booknova.Application.Identity.DTOs;
using MediatR;

namespace Booknova.Application.Identity.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<TokenResponse>>;
