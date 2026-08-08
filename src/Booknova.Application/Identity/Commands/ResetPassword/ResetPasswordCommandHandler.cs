using Ardalis.Result;
using Booknova.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Booknova.Application.Identity.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler(UserManager<AppUser> userManager)
    : IRequestHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Error("Invalid password reset request.");

        var identityResult = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!identityResult.Succeeded)
        {
            var errors = string.Join(" ", identityResult.Errors.Select(e => e.Description));
            return Result.Error(errors);
        }

        return Result.Success();
    }
}
