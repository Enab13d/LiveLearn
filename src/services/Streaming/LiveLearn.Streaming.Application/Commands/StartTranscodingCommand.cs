using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by LectureVideoUploadedConsumer. RawObjectKey is relative to the raw-videos bucket.
public sealed record StartTranscodingCommand(
    Guid VideoId,
    Guid LectureId,
    Guid CourseId,
    string RawObjectKey) : ICommand;
