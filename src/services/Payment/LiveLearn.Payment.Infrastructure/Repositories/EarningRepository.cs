using System.Linq.Expressions;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Repositories;


// No unique-violation or concurrency translation: both propagate, and the entry point's retry re-runs
// the handler's guard on fresh state (D9).
internal sealed class EarningRepository(WriteDbContext dbContext) : IEarningRepository
{
    public async Task AddAsync(Earning entity, CancellationToken ct = default)
    {
        await dbContext.Earnings.AddAsync(entity, ct);
    }

    public void Delete(Earning entity)
    {
        dbContext.Earnings.Remove(entity);
    }

    public async Task<IEnumerable<Earning>> FindAsync(Expression<Func<Earning, bool>> predicate, CancellationToken ct = default)
    {
        return await dbContext.Earnings
            .Where(predicate)
            .ToListAsync(ct);
    }

    public async Task<Earning?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Earnings.FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<Earning?> GetByOrderLineIdAsync(Guid orderLineId, CancellationToken ct = default)
    {
        return await dbContext.Earnings.FirstOrDefaultAsync(e => e.OrderLineId == orderLineId, ct);
    }

    public void Update(Earning entity)
    {
        dbContext.Earnings.Update(entity);
    }
}
