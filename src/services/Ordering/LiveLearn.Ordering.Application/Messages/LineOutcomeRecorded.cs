namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal reply to RecordLineEnrolled / RecordLineEnrollmentFailed; once IsSettled, the saga
// publishes OrderSettled (O8).
public sealed record LineOutcomeRecorded(Guid OrderId, Guid OrderLineId, Guid StudentId, bool IsSettled);
