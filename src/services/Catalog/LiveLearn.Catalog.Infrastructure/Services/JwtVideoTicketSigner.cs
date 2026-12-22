using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace LiveLearn.Catalog.Infrastructure.Services;


// Signs every ticket kind with Catalog's one ES256 key. Their audiences differ, which is what keeps
// Streaming from accepting one in place of another; progress tickets also carry their own "typ".
internal sealed class JwtVideoTicketSigner : IWatchTicketSigner, IVideoProgressTicketSigner, ILiveTicketSigner, IDisposable
{
    // the JWT "typ" header of progress tickets; watch tickets keep the default "JWT"
    private const string ProgressTokenType = "video-progress+jwt";

    private readonly WatchTicketOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ECDsa _key;
    private readonly SigningCredentials _signingCredentials;
    private readonly JwtSecurityTokenHandler _tokenHandler = new();

    public JwtVideoTicketSigner(IOptions<WatchTicketOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
        _key = ECDsa.Create();
        _key.ImportPkcs8PrivateKey(Convert.FromBase64String(_options.PrivateKey), out _);
        _signingCredentials = new SigningCredentials(new ECDsaSecurityKey(_key), SecurityAlgorithms.EcdsaSha256);
    }

    public WatchTicketDto IssueWatchTicket(Guid userId, Guid lectureId, Guid videoId)
    {
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.TtlMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([
                new Claim("sub", userId.ToString()),
                new Claim("lectureId", lectureId.ToString()),
                new Claim("videoId", videoId.ToString())
            ]),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingCredentials
        };

        var token = _tokenHandler.CreateToken(tokenDescriptor);

        return new WatchTicketDto(_tokenHandler.WriteToken(token), videoId, expiresAt);
    }

    public ProgressTicketDto IssueProgressTicket(Guid userId, Guid videoId)
    {
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.ProgressTtlMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([
                new Claim("sub", userId.ToString()),
                new Claim("videoId", videoId.ToString())
            ]),
            Issuer = _options.Issuer,
            Audience = _options.ProgressAudience,
            TokenType = ProgressTokenType,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingCredentials
        };

        var token = _tokenHandler.CreateToken(tokenDescriptor);

        return new ProgressTicketDto(_tokenHandler.WriteToken(token), videoId, expiresAt);
    }

    public LiveTicketDto IssueHostTicket(Guid userId, Guid courseId) =>
        IssueLiveTicket(userId, courseId, _options.LiveHostAudience, _options.LiveHostTtlMinutes);

    public LiveTicketDto IssueWatchTicket(Guid userId, Guid courseId) =>
        IssueLiveTicket(userId, courseId, _options.LiveWatchAudience, _options.LiveWatchTtlMinutes);

    private LiveTicketDto IssueLiveTicket(Guid userId, Guid courseId, string audience, int ttlMinutes)
    {
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(ttlMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([
                new Claim("sub", userId.ToString()),
                new Claim("courseId", courseId.ToString())
            ]),
            Issuer = _options.Issuer,
            Audience = audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingCredentials
        };

        var token = _tokenHandler.CreateToken(tokenDescriptor);

        return new LiveTicketDto(_tokenHandler.WriteToken(token), courseId, expiresAt);
    }

    public void Dispose() => _key.Dispose();
}
