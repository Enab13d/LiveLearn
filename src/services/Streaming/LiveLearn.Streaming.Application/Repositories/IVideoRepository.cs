using LiveLearn.Streaming.Domain.Entities;

namespace LiveLearn.Streaming.Application.Repositories;


// MongoDB has no unit of work: every call writes immediately.
public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task AddAsync(Video video, CancellationToken ct = default);

    Task UpdateAsync(Video video, CancellationToken ct = default);
}
