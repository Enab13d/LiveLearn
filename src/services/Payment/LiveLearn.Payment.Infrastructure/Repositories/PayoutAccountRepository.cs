using System.Linq.Expressions;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Repositories;


// No unique-violation or concurrency translation: both propagate, and the entry point's retry re-runs
// the handler's guard on fresh state (D9).
internal sealed class PayoutAccountRepository(WriteDbContext dbContext) : IPayoutAccountRepository
{
    public async Task AddAsync(PayoutAccount entity, CancellationToken ct = default)
    {
        await dbContext.PayoutAccounts.AddAsync(entity, ct);
    }

    public void Delete(PayoutAccount entity)
    {
        dbContext.PayoutAccounts.Remove(entity);
    }

    public async Task<IEnumerable<PayoutAccount>> FindAsync(Expression<Func<PayoutAccount, bool>> predicate, CancellationToken ct = default)
    {
        return await dbContext.PayoutAccounts
            .Where(predicate)
            .ToListAsync(ct);
    }

    public async Task<PayoutAccount?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.PayoutAccounts.FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<PayoutAccount?> GetByTutorIdAsync(Guid tutorId, CancellationToken ct = default)
    {
        return await dbContext.PayoutAccounts.FirstOrDefaultAsync(e => e.TutorId == tutorId, ct);
    }

    public async Task<PayoutAccount?> GetByStripeAccountIdAsync(string stripeAccountId, CancellationToken ct = default)
    {
        return await dbContext.PayoutAccounts.FirstOrDefaultAsync(e => e.StripeAccountId == stripeAccountId, ct);
    }

    public void Update(PayoutAccount entity)
    {
        dbContext.PayoutAccounts.Update(entity);
    }
}
