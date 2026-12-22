namespace LiveLearn.Streaming.Domain.ValueObjects;

// SenderName is copied from the sender's access token when the message is posted.
public sealed record ChatMessage(Guid SenderId, string SenderName, string Content, DateTimeOffset SentAt);
