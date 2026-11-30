namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal reply to CancelOrder: the order is Cancelled; the saga publishes OrderCancelled (O8).
public sealed record OrderCancellationRecorded(Guid OrderId, Guid StudentId, string Reason);
