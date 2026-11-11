namespace LiveLearn.Contracts.Payment;

// The refund of this line failed: rejected by Stripe, failed or canceled while pending, or failed after
// OrderLineRefunded was published. Final: support returns the money by other means (D6). Access was
// revoked only if OrderLineRefunded came first.
public sealed record OrderLineRefundFailed(
    Guid OrderId,
    Guid OrderLineId,
    Guid CourseId,
    Guid StudentId,
    DateTimeOffset OccurredOn
);
