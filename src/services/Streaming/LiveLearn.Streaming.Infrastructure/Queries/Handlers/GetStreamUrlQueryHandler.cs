using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Queries;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Infrastructure.Queries.Handlers;


// No call to Catalog or Enrollment: the ticket is the access decision, so revocation is bounded by its TTL.
internal sealed class GetStreamUrlQueryHandler(
    IWatchTicketValidator watchTicketValidator,
    ICurrentUser currentUser,
    IVideoRepository videoRepository,
    IStorageService storageService) : IQueryHandler<GetStreamUrlQuery, StreamUrlDto>
{
    public async Task<Result<StreamUrlDto>> Handle(GetStreamUrlQuery request, CancellationToken ct)
    {
        // The ticket is checked first, so an invalid one never reveals whether the video exists.
        var ticket = watchTicketValidator.Validate(request.WatchTicket, request.VideoId);
        if (ticket is null || ticket.UserId != currentUser.UserId)
            return Result<StreamUrlDto>.Failure(VideoErrors.InvalidWatchTicket);

        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result<StreamUrlDto>.Failure(VideoErrors.NotFound);
        if (video.Status != VideoStatus.Ready) return Result<StreamUrlDto>.Failure(VideoErrors.NotReady);

        var url = storageService.GetHlsFileUrl($"{video.HlsKeyPrefix}/master.m3u8", ticket.ExpiresAt);

        return new StreamUrlDto(url, ticket.ExpiresAt);
    }
}
