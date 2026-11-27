namespace LiveLearn.Contracts.Ordering;

// Published by Ordering once every line of a paid order is enrolled or has failed enrollment (a failed line is sent for refund);
// lets Notification tell the student (O8, O10).
public sealed record OrderSettled(
    Guid OrderId,
    Guid StudentId,
    DateTimeOffset OccurredOn
);
