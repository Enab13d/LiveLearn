using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LiveLearn.Streaming.Infrastructure.Services;


// Every ticket kind is signed with the same Catalog key; their audiences keep one from standing in for another.
internal sealed class JwtVideoTicketValidator : IWatchTicketValidator, IVideoProgressTicketValidator, ILiveTicketValidator, IDisposable
{
    // Matches the typ Catalog's signer gives progress tickets.
    private const string ProgressTokenType = "video-progress+jwt";

    private readonly ECDsa _key;
    private readonly TokenValidationParameters _watchParameters;
    private readonly TokenValidationParameters _progressParameters;
    private readonly TokenValidationParameters _liveHostParameters;
    private readonly TokenValidationParameters _liveWatchParameters;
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

        _liveHostParameters = LiveParameters(options.Value, options.Value.LiveHostAudience);
        _liveWatchParameters = LiveParameters(options.Value, options.Value.LiveWatchAudience);
    }

    private TokenValidationParameters LiveParameters(WatchTicketOptions options, string audience) => new()
    {
        ValidIssuer = options.Issuer,
        ValidAudience = audience,
        IssuerSigningKey = new ECDsaSecurityKey(_key),
        ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
    };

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

    public ValidatedLiveTicket? ValidateHostTicket(string ticket) =>
        ValidateLive(ticket, _liveHostParameters) is var (userId, courseId) ? new ValidatedLiveTicket(userId, courseId) : null;

    public Guid? ValidateWatchTicket(string ticket, Guid courseId) =>
        ValidateLive(ticket, _liveWatchParameters) is var (userId, ticketCourseId) && ticketCourseId == courseId ? userId : null;

    private (Guid UserId, Guid CourseId)? ValidateLive(string ticket, TokenValidationParameters parameters)
    {
        try
        {
            var principal = _tokenHandler.ValidateToken(ticket, parameters, out _);

            return TryGetGuid(principal, "sub", out var userId) && TryGetGuid(principal, "courseId", out var courseId)
                ? (userId, courseId)
                : null;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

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
