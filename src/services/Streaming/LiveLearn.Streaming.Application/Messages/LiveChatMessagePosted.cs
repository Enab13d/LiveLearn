namespace LiveLearn.Streaming.Application.Messages;

// Streaming-internal: a chat message to push to the session's viewers on every instance. Published through the
// outbox, so it goes out only once the message is stored.
public sealed record LiveChatMessagePosted(Guid SessionId, Guid SenderId, string SenderName, string Content, DateTimeOffset SentAt);
