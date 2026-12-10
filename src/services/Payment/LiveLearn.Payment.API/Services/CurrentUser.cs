using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LiveLearn.Payment.Application.Services;

namespace LiveLearn.Payment.API.Services;


internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => Guid.Parse(Claim(JwtRegisteredClaimNames.Sub) ?? Guid.Empty.ToString());

    public string? Email => Claim(JwtRegisteredClaimNames.Email);

    public string? Name => Claim(JwtRegisteredClaimNames.Name);

    private string? Claim(string type) => httpContextAccessor.HttpContext?.User.FindFirstValue(type);
}
