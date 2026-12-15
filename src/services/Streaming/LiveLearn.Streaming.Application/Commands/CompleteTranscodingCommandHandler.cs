using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


internal sealed class CompleteTranscodingCommandHandler(IVideoRepository videoRepository, TimeProvider timeProvider)
    : ICommandHandler<CompleteTranscodingCommand>
{
    public async Task<Result> Handle(CompleteTranscodingCommand request, CancellationToken ct)
    {
        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result.Failure(VideoErrors.NotFound);

        // MarkReady raises VideoTranscodingCompletedDomainEvent; its handler stages the integration event in the
        // outbox, committed with this update.
        video.MarkReady(request.HlsKeyPrefix, request.Duration, request.FileSizeBytes, timeProvider.GetUtcNow());

        await videoRepository.UpdateAsync(video, ct);

        return Result.Success();
    }
}
