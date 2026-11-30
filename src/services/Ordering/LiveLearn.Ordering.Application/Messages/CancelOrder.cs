namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal step command, sent by the purchase saga when payment expires, is rejected or times out (O8).
// Reason is carried through to OrderCancelled.
public sealed record CancelOrder(Guid OrderId, string Reason);
