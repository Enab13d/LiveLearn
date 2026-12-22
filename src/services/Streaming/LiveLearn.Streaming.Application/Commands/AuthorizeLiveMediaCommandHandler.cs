using System.Security.Cryptography;
using System.Text;
using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// Streaming is MediaMTX's only gatekeeper: an RTMP publish needs the stream key of a Live session, an HLS read a watch
// ticket for the session's course. Anything else (other actions or protocols, other paths, ended sessions) is refused,
// so viewers can't bypass the gateway by reading RTMP on the host port. MediaMTX authenticates a
// reader once per HLS session, not per segment, so revocation is bounded by how long a viewer keeps watching.
internal sealed class AuthorizeLiveMediaCommandHandler(
    ILiveSessionRepository repository,
    ILiveTicketValidator ticketValidator) : ICommandHandler<AuthorizeLiveMediaCommand>
{
    private const string PathPrefix = "live/";
    private const string PublishAction = "publish";
    private const string ReadAction = "read";
    private const string RtmpProtocol = "rtmp";
    private const string HlsProtocol = "hls";

    public async Task<Result> Handle(AuthorizeLiveMediaCommand request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Token)
            || !IsAllowedProtocol(request.Action, request.Protocol)
            || !request.Path.StartsWith(PathPrefix, StringComparison.Ordinal)
            || !Guid.TryParse(request.Path.AsSpan(PathPrefix.Length), out var sessionId))
            return Result.Failure(LiveSessionErrors.MediaUnauthorized);

        var session = await repository.GetByIdAsync(sessionId, ct);
        if (session is null || session.Status != LiveSessionStatus.Live)
            return Result.Failure(LiveSessionErrors.MediaUnauthorized);

        var allowed = request.Action == PublishAction
            ? CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(StreamKey.Hash(request.Token)), Encoding.ASCII.GetBytes(session.StreamKeyHash))
            : ticketValidator.ValidateWatchTicket(request.Token, session.CourseId) is not null;

        return allowed ? Result.Success() : Result.Failure(LiveSessionErrors.MediaUnauthorized);
    }

    private static bool IsAllowedProtocol(string action, string protocol) =>
        (action, protocol) is (PublishAction, RtmpProtocol) or (ReadAction, HlsProtocol);
}
