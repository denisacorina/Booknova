using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Identity.Commands.ResetPassword;

public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword) : IRequest<Result>;
