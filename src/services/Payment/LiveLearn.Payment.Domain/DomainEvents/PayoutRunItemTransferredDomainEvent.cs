using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


// Stripe made the item's transfer to the tutor (D11).
public sealed record PayoutRunItemTransferredDomainEvent(
    Guid PayoutRunId, Guid PayoutRunItemId, Guid TutorId, PayoutPeriod Period, Money Amount, DateTimeOffset TransferredAt) : IDomainEvent;
