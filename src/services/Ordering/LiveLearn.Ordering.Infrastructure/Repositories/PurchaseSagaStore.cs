using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Infrastructure.Contexts;
using LiveLearn.Ordering.Infrastructure.Sagas;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Ordering.Infrastructure.Repositories;


// One set-based DELETE: no saga instance is loaded, and MassTransit stores the state under its property name.
internal sealed class PurchaseSagaStore(WriteDbContext context) : IPurchaseSagaStore
{
    public Task DeleteFinishedAsync(DateTimeOffset placedBefore, CancellationToken ct)
    {
        return context.PurchaseSagaStates
            .Where(s => s.CurrentState == nameof(PurchaseStateMachine.Settled) || s.CurrentState == nameof(PurchaseStateMachine.Cancelled))
            .Where(s => context.Orders.Any(o => o.Id == s.CorrelationId && o.PlacedAt < placedBefore))
            .ExecuteDeleteAsync(ct);
    }
}
