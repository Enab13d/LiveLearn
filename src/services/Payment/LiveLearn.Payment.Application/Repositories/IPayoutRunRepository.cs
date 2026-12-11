using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Repositories;


// Every lookup loads the run with its items.
public interface IPayoutRunRepository : IRepository<PayoutRun, Guid>
{
    // Period is unique (D11); starting a run checks it first, so a re-run is a no-op.
    Task<PayoutRun?> GetByPeriodAsync(PayoutPeriod period, CancellationToken ct = default);

    // ExecuteTransfer identifies only the item (D11).
    Task<PayoutRun?> GetByItemIdAsync(Guid itemId, CancellationToken ct = default);
}
