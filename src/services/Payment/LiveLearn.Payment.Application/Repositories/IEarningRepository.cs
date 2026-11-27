using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Repositories;


public interface IEarningRepository : IRepository<Earning, Guid>
{
    // One earning per order line (D13); refund events identify it by the line.
    Task<Earning?> GetByOrderLineIdAsync(Guid orderLineId, CancellationToken ct = default);
}
