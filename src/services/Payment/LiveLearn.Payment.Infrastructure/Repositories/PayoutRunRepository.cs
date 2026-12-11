using System.Linq.Expressions;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Repositories;


// No unique-violation or concurrency translation: both propagate, and the entry point's retry re-runs
// the handler's guard on fresh state (D9).
internal sealed class PayoutRunRepository(WriteDbContext dbContext) : IPayoutRunRepository
{
    public async Task AddAsync(PayoutRun entity, CancellationToken ct = default)
    {
        await dbContext.PayoutRuns.AddAsync(entity, ct);
    }

    public void Delete(PayoutRun entity)
    {
        dbContext.PayoutRuns.Remove(entity);
    }

    public async Task<IEnumerable<PayoutRun>> FindAsync(Expression<Func<PayoutRun, bool>> predicate, CancellationToken ct = default)
    {
        return await dbContext.PayoutRuns
            .Include(e => e.Items)
            .Where(predicate)
            .ToListAsync(ct);
    }

    public async Task<PayoutRun?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.PayoutRuns
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<PayoutRun?> GetByPeriodAsync(PayoutPeriod period, CancellationToken ct = default)
    {
        return await dbContext.PayoutRuns
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Period == period, ct);
    }

    public async Task<PayoutRun?> GetByItemIdAsync(Guid itemId, CancellationToken ct = default)
    {
        return await dbContext.PayoutRuns
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Items.Any(i => i.Id == itemId), ct);
    }

    public void Update(PayoutRun entity)
    {
        dbContext.PayoutRuns.Update(entity);
    }
}
