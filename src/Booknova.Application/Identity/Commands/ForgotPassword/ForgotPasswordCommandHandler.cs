using System.Net;
using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Booknova.Application.Identity.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler(
    UserManager<AppUser> userManager,
    IBookingNotificationService notificationService,
    IConfiguration configuration)
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is not null && user.IsActive)
        {
            var rawToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var frontendBase = configuration["App:FrontendBaseUrl"] ?? "https://localhost:7279";
            var resetLink = $"{frontendBase}/reset-password?token={WebUtility.UrlEncode(rawToken)}&email={WebUtility.UrlEncode(request.Email)}";

            await notificationService.SendPasswordResetAsync(request.Email, resetLink, ct);
        }

        return Result.Success();
    }
}
