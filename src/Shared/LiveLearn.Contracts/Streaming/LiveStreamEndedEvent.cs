namespace LiveLearn.Contracts.Streaming;


public sealed record LiveStreamEndedEvent(
    Guid SessionId,
    Guid CourseId,
    DateTimeOffset EndedAt
);
