using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;

namespace LiveLearn.Streaming.Application.Commands;


internal sealed class StartTranscodingCommandHandler(
    IVideoRepository videoRepository,
    ITranscodeQueue transcodeQueue) : ICommandHandler<StartTranscodingCommand>
{
    public async Task<Result> Handle(StartTranscodingCommand request, CancellationToken ct)
    {
        // Idempotent on VideoId (_id). Saving and enqueuing aren't atomic and the queue is in memory, so a
        // redelivery while the video is still Processing enqueues it again; the worker skips a video that
        // is no longer Processing, so a duplicate job is harmless.
        var existing = await videoRepository.GetByIdAsync(request.VideoId, ct);
        if (existing is not null)
        {
            if (existing.Status == VideoStatus.Processing)
                await transcodeQueue.EnqueueAsync(existing.Id, ct);

            return Result.Success();
        }

        var video = Video.Create(request.VideoId, request.LectureId, request.CourseId, request.RawObjectKey);

        await videoRepository.AddAsync(video, ct);
        await transcodeQueue.EnqueueAsync(video.Id, ct);

        return Result.Success();
    }
}
