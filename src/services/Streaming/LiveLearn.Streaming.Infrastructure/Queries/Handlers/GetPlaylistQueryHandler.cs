using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Queries;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Infrastructure.Queries.Handlers;


// The bucket is private, so relative links in the stored playlists would get 403 from MinIO. The master playlist's
// rendition links are pointed back here with the ticket; a rendition playlist's segment links become presigned
// MinIO URLs, so the video bytes never pass through this service.
internal sealed class GetPlaylistQueryHandler(
    IWatchTicketValidator watchTicketValidator,
    IVideoRepository videoRepository,
    IStorageService storageService,
    TimeProvider timeProvider) : IQueryHandler<GetPlaylistQuery, string>
{
    public async Task<Result<string>> Handle(GetPlaylistQuery request, CancellationToken ct)
    {
        // The ticket is checked first, so an invalid one never reveals whether the video exists.
        var ticket = watchTicketValidator.Validate(request.WatchTicket, request.VideoId);
        if (ticket is null) return Result<string>.Failure(VideoErrors.InvalidWatchTicket);

        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result<string>.Failure(VideoErrors.NotFound);
        if (video.Status != VideoStatus.Ready) return Result<string>.Failure(VideoErrors.NotReady);

        var deadline = video.GetPlaybackDeadline(ticket.ExpiresAt);
        if (deadline <= timeProvider.GetUtcNow()) return Result<string>.Failure(VideoErrors.InvalidWatchTicket);

        var key = request.Rendition is null
            ? $"{video.HlsKeyPrefix}/master.m3u8"
            : $"{video.HlsKeyPrefix}/{request.Rendition}/index.m3u8";
        var playlist = await storageService.ReadHlsTextFileAsync(key, ct);
        if (playlist is null) return Result<string>.Failure(VideoErrors.NotFound);

        // Every non-tag line is a URI. The transcoder writes no URI attributes (no EXT-X-MAP, EXT-X-KEY or
        // EXT-X-MEDIA), so tags are left as they are.
        var ticketQuery = $"?ticket={Uri.EscapeDataString(request.WatchTicket)}";
        var lines = playlist.Split('\n').Select(line =>
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Length == 0 || trimmed.StartsWith('#')) return trimmed;

            return request.Rendition is null
                ? trimmed + ticketQuery
                : storageService.GetHlsFileUrl($"{video.HlsKeyPrefix}/{request.Rendition}/{trimmed}", deadline);
        });

        return string.Join('\n', lines);
    }
}
