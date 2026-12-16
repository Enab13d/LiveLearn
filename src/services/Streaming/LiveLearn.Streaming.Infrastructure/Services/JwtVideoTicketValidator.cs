using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LiveLearn.Streaming.Infrastructure.Services;


// Both ticket kinds are signed with the same Catalog key; their audiences keep one from standing in for the other.
internal sealed class JwtVideoTicketValidator : IWatchTicketValidator, IVideoProgressTicketValidator, IDisposable
{
    // Matches the typ Catalog's signer gives progress tickets.
    private const string ProgressTokenType = "video-progress+jwt";

    private readonly ECDsa _key;
    private readonly TokenValidationParameters _watchParameters;
    private readonly TokenValidationParameters _progressParameters;
    // Keeps "sub" as is instead of mapping it to the long NameIdentifier claim type.
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public JwtVideoTicketValidator(IOptions<WatchTicketOptions> options)
    {
        _key = ECDsa.Create();
        _key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(options.Value.PublicKey), out _);

        _watchParameters = new TokenValidationParameters
        {
            ValidIssuer = options.Value.Issuer,
            ValidAudience = options.Value.Audience,
            IssuerSigningKey = new ECDsaSecurityKey(_key),
            ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
            // The handlers check expiry against their own deadlines (see IWatchTicketValidator).
            ValidateLifetime = false,
        };

        _progressParameters = new TokenValidationParameters
        {
            ValidIssuer = options.Value.Issuer,
            ValidAudience = options.Value.ProgressAudience,
            ValidTypes = [ProgressTokenType],
            IssuerSigningKey = new ECDsaSecurityKey(_key),
            ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
        };
    }

    public ValidatedWatchTicket? Validate(string ticket, Guid videoId)
    {
        var validated = ValidateForVideo(ticket, videoId, _watchParameters);

        // With lifetime validation off, a ticket without "exp" would otherwise never expire.
        if (validated is not var (userId, token) || token.ValidTo == DateTime.MinValue)
            return null;

        return new ValidatedWatchTicket(userId, new DateTimeOffset(token.ValidTo, TimeSpan.Zero));
    }

    Guid? IVideoProgressTicketValidator.Validate(string ticket, Guid videoId) =>
        ValidateForVideo(ticket, videoId, _progressParameters)?.UserId;

    private (Guid UserId, SecurityToken Token)? ValidateForVideo(string ticket, Guid videoId, TokenValidationParameters parameters)
    {
        try
        {
            var principal = _tokenHandler.ValidateToken(ticket, parameters, out var token);

            if (!TryGetGuid(principal, "videoId", out var ticketVideoId) || ticketVideoId != videoId)
                return null;

            return TryGetGuid(principal, "sub", out var userId) ? (userId, token) : null;
        }
        // Malformed tokens throw ArgumentException subtypes, failed checks SecurityTokenException subtypes.
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    private static bool TryGetGuid(ClaimsPrincipal principal, string claimType, out Guid value) =>
        Guid.TryParse(principal.FindFirst(claimType)?.Value, out value);

    public void Dispose() => _key.Dispose();
}
