using Booknova.Domain.Identity;

namespace Booknova.Application.Common.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(AppUser user, IList<string> roles);
    string GenerateRefreshToken();
}
