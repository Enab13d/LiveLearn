using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// A platform payout as re-read for its webhook. ArrivedAt is when the money reached LiveLearn's bank (or is
// expected to, while in transit).
public sealed record PlatformPayoutState(Money Amount, PlatformPayoutStatus Status, DateTimeOffset ArrivedAt);

public enum PlatformPayoutStatus
{
    // Created or on its way to the bank.
    InTransit,
    Paid,
    // Failed or canceled; the money went back to the balance.
    Failed
}
