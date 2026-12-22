using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LiveLearn.Certificate.Application.Services;

namespace LiveLearn.Certificate.API.Services;


internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => Guid.Parse(
        httpContextAccessor.HttpContext?.User
            .FindFirstValue(JwtRegisteredClaimNames.Sub) ?? Guid.Empty.ToString());
}
