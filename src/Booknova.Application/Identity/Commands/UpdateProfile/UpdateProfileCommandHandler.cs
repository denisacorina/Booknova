using Ardalis.Result;
using Booknova.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Booknova.Application.Identity.Commands.UpdateProfile;

public sealed class UpdateProfileCommandHandler(UserManager<AppUser> userManager)
    : IRequestHandler<UpdateProfileCommand, Result>
{
    public async Task<Result> Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null) return Result.NotFound("User not found");

        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            return Result.Invalid(new ValidationError("First and last name are required"));

        user.UpdateProfile(request.FirstName.Trim(), request.LastName.Trim());
        var result = await userManager.UpdateAsync(user);

        return result.Succeeded
            ? Result.Success()
            : Result.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
