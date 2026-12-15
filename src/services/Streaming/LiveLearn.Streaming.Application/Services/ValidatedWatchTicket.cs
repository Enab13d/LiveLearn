namespace LiveLearn.Streaming.Application.Services;


public sealed record ValidatedWatchTicket(Guid UserId, DateTimeOffset ExpiresAt);
