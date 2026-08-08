using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Identity.Commands.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : IRequest<Result>;
