using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Queries;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LiveLearn.Streaming.Infrastructure.Queries.Handlers;


// No call to Catalog or Enrollment: the ticket is the access decision, so revocation is bounded by its TTL
// plus the video's duration (see Video.GetPlaybackDeadline).
internal sealed class GetStreamUrlQueryHandler(
    IWatchTicketValidator watchTicketValidator,
    ICurrentUser currentUser,
    IVideoRepository videoRepository,
    IOptions<PlaybackOptions> options,
    TimeProvider timeProvider) : IQueryHandler<GetStreamUrlQuery, StreamUrlDto>
{
    public async Task<Result<StreamUrlDto>> Handle(GetStreamUrlQuery request, CancellationToken ct)
    {
        // The ticket is checked first, so an invalid one never reveals whether the video exists.
        var ticket = watchTicketValidator.Validate(request.WatchTicket, request.VideoId);
        if (ticket is null || ticket.ExpiresAt <= timeProvider.GetUtcNow() || ticket.UserId != currentUser.UserId)
            return Result<StreamUrlDto>.Failure(VideoErrors.InvalidWatchTicket);

        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result<StreamUrlDto>.Failure(VideoErrors.NotFound);
        if (video.Status != VideoStatus.Ready) return Result<StreamUrlDto>.Failure(VideoErrors.NotReady);

        // Matches the master playlist route of VideosController; the playlists carry the ticket on to the renditions.
        var url = $"{options.Value.PlaylistBaseUrl}/api/videos/{video.Id}/hls/master.m3u8?ticket={Uri.EscapeDataString(request.WatchTicket)}";

        return new StreamUrlDto(url, video.GetPlaybackDeadline(ticket.ExpiresAt));
    }
}
