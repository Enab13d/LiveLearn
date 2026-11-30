namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal: starts the purchase saga (O8). Published through the outbox in the placement transaction.
// Carries everything the saga needs for RequestPayment, so the saga never queries.
public sealed record OrderPlaced(Guid OrderId, Guid StudentId, IReadOnlyList<OrderPlacedLine> Lines, DateTimeOffset OccurredOn);

public sealed record OrderPlacedLine(Guid OrderLineId, Guid CourseId, Guid TutorId, string CourseTitle, decimal Price);
