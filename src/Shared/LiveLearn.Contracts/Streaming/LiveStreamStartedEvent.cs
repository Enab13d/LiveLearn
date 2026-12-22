namespace LiveLearn.Contracts.Streaming;


public sealed record LiveStreamStartedEvent(
    Guid SessionId,
    Guid CourseId,
    Guid HostId,
    string Title,
    DateTimeOffset StartedAt
);
