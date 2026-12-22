namespace LiveLearn.Streaming.Application.Dto;


// PlaybackUrl carries no credential: hls.js sends the watch ticket as a bearer token.
public sealed record ActiveLiveSessionDto(Guid SessionId, Guid CourseId, Guid HostId, string Title, DateTimeOffset StartedAt, string PlaybackUrl);
