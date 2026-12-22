using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.ValueObjects;

namespace LiveLearn.Streaming.Application.Repositories;


// MongoDB has no unit of work: every call writes immediately.
public interface ILiveSessionRepository
{
    Task<LiveSession?> GetByIdAsync(Guid id, CancellationToken ct = default);

    // The course's Live session; there is at most one.
    Task<LiveSession?> GetLiveByCourseIdAsync(Guid courseId, CancellationToken ct = default);

    Task AddAsync(LiveSession session, CancellationToken ct = default);

    // Writes Status and EndedAt only, so a chat message appended meanwhile is never overwritten.
    Task UpdateStatusAsync(LiveSession session, CancellationToken ct = default);

    // Appends one message and trims the stored chat to LiveSession.ChatHistoryLimit, atomically, so concurrent
    // posts never overwrite each other.
    Task AppendChatMessageAsync(LiveSession session, ChatMessage message, CancellationToken ct = default);
}
