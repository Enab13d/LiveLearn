namespace LiveLearn.Contracts.Ordering;

// Published by Ordering when an order is cancelled before payment (session expired, payment request
// rejected or payment timeout); lets Notification tell the student (O8, O10).
public sealed record OrderCancelled(
    Guid OrderId,
    Guid StudentId,
    string Reason,
    DateTimeOffset OccurredOn
);
