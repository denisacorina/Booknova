using Ardalis.Result;
using Booknova.Application.Identity.DTOs;
using MediatR;

namespace Booknova.Application.Identity.Commands.RefreshTokens;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<Result<TokenResponse>>;
