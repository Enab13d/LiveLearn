namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal step command, sent by the purchase saga on StudentEnrolled (O8).
public sealed record RecordLineEnrolled(Guid OrderId, Guid OrderLineId);
