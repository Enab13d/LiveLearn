namespace LiveLearn.Streaming.Application.Dto;


// Presigned GET URL for the master playlist; it expires no later than the watch ticket.
public sealed record StreamUrlDto(string Url, DateTimeOffset ExpiresAt);
