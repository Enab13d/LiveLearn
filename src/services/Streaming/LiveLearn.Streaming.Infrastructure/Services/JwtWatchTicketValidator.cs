using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LiveLearn.Streaming.Infrastructure.Services;


internal sealed class JwtWatchTicketValidator : IWatchTicketValidator, IDisposable
{
    private readonly ECDsa _key;
    private readonly TokenValidationParameters _validationParameters;
    // Keeps "sub" as is instead of mapping it to the long NameIdentifier claim type.
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public JwtWatchTicketValidator(IOptions<WatchTicketOptions> options)
    {
        _key = ECDsa.Create();
        _key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(options.Value.PublicKey), out _);

        _validationParameters = new TokenValidationParameters
        {
            ValidIssuer = options.Value.Issuer,
            ValidAudience = options.Value.Audience,
            IssuerSigningKey = new ECDsaSecurityKey(_key),
            ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
            // The ticket lives only minutes; without skew an expired ticket never gets a (dead) stream URL.
            ClockSkew = TimeSpan.Zero,
        };
    }

    public ValidatedWatchTicket? Validate(string ticket, Guid videoId)
    {
        try
        {
            var principal = _tokenHandler.ValidateToken(ticket, _validationParameters, out var token);

            if (!Guid.TryParse(principal.FindFirst("videoId")?.Value, out var ticketVideoId) || ticketVideoId != videoId)
                return null;

            if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId))
                return null;

            return new ValidatedWatchTicket(userId, new DateTimeOffset(token.ValidTo, TimeSpan.Zero));
        }
        // Malformed tokens throw ArgumentException subtypes, failed checks SecurityTokenException subtypes.
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    public void Dispose() => _key.Dispose();
}
