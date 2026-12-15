using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


internal sealed class FailTranscodingCommandHandler(IVideoRepository videoRepository, TimeProvider timeProvider)
    : ICommandHandler<FailTranscodingCommand>
{
    public async Task<Result> Handle(FailTranscodingCommand request, CancellationToken ct)
    {
        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result.Failure(VideoErrors.NotFound);

        // MarkFailed raises VideoTranscodingFailedDomainEvent; its handler stages the integration event in the
        // outbox, committed with this update.
        video.MarkFailed(timeProvider.GetUtcNow());

        await videoRepository.UpdateAsync(video, ct);

        return Result.Success();
    }
}
