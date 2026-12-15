using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;

namespace LiveLearn.Streaming.Application.Commands;


internal sealed class StartTranscodingCommandHandler(IVideoRepository videoRepository) : ICommandHandler<StartTranscodingCommand>
{
    public async Task<Result> Handle(StartTranscodingCommand request, CancellationToken ct)
    {
        // Idempotent on VideoId (_id): a redelivered upload event finds the video and changes nothing.
        // A concurrent duplicate fails on the _id key and its retry lands here.
        if (await videoRepository.GetByIdAsync(request.VideoId, ct) is not null)
            return Result.Success();

        // Video.Create raises VideoCreatedDomainEvent; its handler stages TranscodeVideo in the outbox, so the
        // job is queued only after this transaction commits.
        var video = Video.Create(request.VideoId, request.LectureId, request.CourseId, request.RawObjectKey);

        await videoRepository.AddAsync(video, ct);

        return Result.Success();
    }
}
