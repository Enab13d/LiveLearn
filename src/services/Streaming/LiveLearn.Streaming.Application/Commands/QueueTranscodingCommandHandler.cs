using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


internal sealed class QueueTranscodingCommandHandler(
    IVideoRepository videoRepository,
    ITranscodeQueue transcodeQueue) : ICommandHandler<QueueTranscodingCommand>
{
    public async Task<Result> Handle(QueueTranscodingCommand request, CancellationToken ct)
    {
        var video = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (video is null) return Result.Failure(VideoErrors.NotFound);

        // A late redelivery for a finished video queues nothing; the worker also skips a video that is no
        // longer Processing, so a duplicate job is harmless.
        if (video.Status == VideoStatus.Processing)
            await transcodeQueue.EnqueueAsync(video.Id, ct);

        return Result.Success();
    }
}
