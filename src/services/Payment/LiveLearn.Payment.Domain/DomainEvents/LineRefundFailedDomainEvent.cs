using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


// WasConfirmed: the line had been Refunded (OrderLineRefunded already published) before Stripe reported the failure.
// LinePrice: owed back to the student when the failure follows a confirmed refund (D8).
public sealed record LineRefundFailedDomainEvent(Guid OrderPaymentId, Guid OrderId, Guid OrderLineId, Guid CourseId, Guid StudentId, Money LinePrice, bool WasConfirmed, DateTimeOffset FailedAt) : IDomainEvent;
