using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Identity.Commands.UpdateProfile;

public sealed record UpdateProfileCommand(Guid UserId, string FirstName, string LastName)
    : IRequest<Result>;

public sealed record UpdateProfileResponse(string FirstName, string LastName, string FullName);
