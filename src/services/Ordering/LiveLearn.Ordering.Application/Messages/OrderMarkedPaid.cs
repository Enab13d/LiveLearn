namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal reply to MarkOrderPaid: the order is Paid; the saga publishes EnrollStudent per line (O8).
public sealed record OrderMarkedPaid(Guid OrderId, IReadOnlyList<OrderMarkedPaidLine> Lines);

public sealed record OrderMarkedPaidLine(Guid OrderLineId, Guid StudentId, Guid CourseId);
