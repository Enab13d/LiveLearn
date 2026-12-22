namespace LiveLearn.Streaming.Application.Dto;


// The host pastes ServerUrl and StreamKey into OBS. StreamKey is "{sessionId}?token={secret}" (MediaMTX reads the
// path and the token from it) and is shown only once.
public sealed record StartedLiveSessionDto(Guid SessionId, string ServerUrl, string StreamKey);
