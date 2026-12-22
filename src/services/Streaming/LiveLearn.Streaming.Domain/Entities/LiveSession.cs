using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.DomainEvents;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;
using LiveLearn.Streaming.Domain.ValueObjects;

namespace LiveLearn.Streaming.Domain.Entities;


// A course's live stream with its chat, Live from the moment the host starts it until the host ends it.
// Ownership and enrollment stay in Catalog: its live tickets carry them. At most one Live session per
// course; the repository's unique partial index on CourseId enforces it.
public sealed class LiveSession : AggregateRoot<Guid>
{
    public const int MaxMessageLength = 500;

    // Only the latest messages are kept: joining viewers get them as the chat history.
    public const int ChatHistoryLimit = 50;

    // Not readonly: the MongoDB driver can only set a writable field when it loads a session.
    private List<ChatMessage> _chat = [];

    public Guid CourseId { get; private set; }

    public Guid HostId { get; private set; }

    public string Title { get; private set; } = null!;

    public LiveSessionStatus Status { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    // Null while Live.
    public DateTimeOffset? EndedAt { get; private set; }

    // Hash of the one-time stream key OBS publishes with; the key itself is never stored.
    public string StreamKeyHash { get; private set; } = null!;

    public IReadOnlyCollection<ChatMessage> Chat => _chat.AsReadOnly();

    private LiveSession() { }

    public static LiveSession Start(Guid sessionId, Guid courseId, Guid hostId, string title, string streamKeyHash, DateTimeOffset startedAt)
    {
        var session = new LiveSession()
        {
            Id = sessionId,
            CourseId = courseId,
            HostId = hostId,
            Title = title,
            StreamKeyHash = streamKeyHash,
            Status = LiveSessionStatus.Live,
            StartedAt = startedAt
        };

        session.RaiseDomainEvent(new LiveStreamStartedDomainEvent(sessionId, courseId, hostId, title, startedAt));

        return session;
    }

    // Only from Live; ending an ended session is a no-op.
    public void End(DateTimeOffset endedAt)
    {
        if (Status != LiveSessionStatus.Live) return;

        Status = LiveSessionStatus.Ended;
        EndedAt = endedAt;
        RaiseDomainEvent(new LiveStreamEndedDomainEvent(Id, CourseId, endedAt));
    }

    public Result<ChatMessage> PostMessage(Guid senderId, string senderName, string content, DateTimeOffset sentAt)
    {
        if (Status != LiveSessionStatus.Live) return Result<ChatMessage>.Failure(LiveSessionErrors.NotLive);

        var trimmed = content.Trim();
        if (trimmed.Length == 0 || trimmed.Length > MaxMessageLength)
            return Result<ChatMessage>.Failure(LiveSessionErrors.InvalidMessageContent);

        var message = new ChatMessage(senderId, senderName, trimmed, sentAt);
        _chat.Add(message);
        if (_chat.Count > ChatHistoryLimit) _chat.RemoveRange(0, _chat.Count - ChatHistoryLimit);
        RaiseDomainEvent(new ChatMessagePostedDomainEvent(Id, message));

        return message;
    }
}
