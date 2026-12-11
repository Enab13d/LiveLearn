namespace LiveLearn.Payment.Domain.Common;

// One earning paid by a payout run item's transfer, as posted by a Transfer entry.
public sealed record TransferredEarning(Guid OrderId, Guid OrderLineId, Money Amount);
