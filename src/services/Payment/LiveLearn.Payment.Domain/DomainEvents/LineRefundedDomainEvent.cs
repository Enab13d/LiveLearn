using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


// LinePrice: the ledger splits it again with the earning's rate to reverse both shares (D5, D8).
public sealed record LineRefundedDomainEvent(Guid OrderPaymentId, Guid OrderId, Guid OrderLineId, Guid CourseId, Guid StudentId, Money LinePrice, DateTimeOffset RefundedAt) : IDomainEvent;
