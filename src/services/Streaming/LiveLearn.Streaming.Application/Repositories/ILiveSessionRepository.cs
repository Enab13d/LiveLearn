using LiveLearn.Streaming.Domain.Entities;

namespace LiveLearn.Streaming.Application.Repositories;


// MongoDB has no unit of work: every call writes immediately.
public interface ILiveSessionRepository
{
    Task<LiveSession?> GetByIdAsync(Guid id, CancellationToken ct = default);

    // The course's Live session; there is at most one.
    Task<LiveSession?> GetLiveByCourseIdAsync(Guid courseId, CancellationToken ct = default);

    Task AddAsync(LiveSession session, CancellationToken ct = default);

    Task UpdateAsync(LiveSession session, CancellationToken ct = default);
}
