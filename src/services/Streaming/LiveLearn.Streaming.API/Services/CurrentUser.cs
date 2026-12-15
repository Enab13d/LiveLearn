using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LiveLearn.Streaming.Application.Services;

namespace LiveLearn.Streaming.API.Services;


internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => Guid.Parse(Claim(JwtRegisteredClaimNames.Sub) ?? Guid.Empty.ToString());

    private string? Claim(string type) => httpContextAccessor.HttpContext?.User.FindFirstValue(type);
}
