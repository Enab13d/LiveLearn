namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal step command, sent by the purchase saga on EnrollmentFailedEvent (O8).
public sealed record RecordLineEnrollmentFailed(Guid OrderId, Guid OrderLineId);
