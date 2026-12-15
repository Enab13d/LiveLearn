namespace LiveLearn.Streaming.Application.Dto;


// URL of the master playlist; it works until ExpiresAt (the ticket's expiry plus the video's duration).
public sealed record StreamUrlDto(string Url, DateTimeOffset ExpiresAt);
