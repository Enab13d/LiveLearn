using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Repositories;


public interface IPayoutAccountRepository : IRepository<PayoutAccount, Guid>
{
    // One account per tutor (D3); onboarding finds it by the token's sub.
    Task<PayoutAccount?> GetByTutorIdAsync(Guid tutorId, CancellationToken ct = default);

    // Stripe's account events identify it only by the connected account ID (D15).
    Task<PayoutAccount?> GetByStripeAccountIdAsync(string stripeAccountId, CancellationToken ct = default);
}
