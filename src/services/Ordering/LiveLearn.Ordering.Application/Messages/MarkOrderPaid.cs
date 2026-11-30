namespace LiveLearn.Ordering.Application.Messages;

// Ordering-internal step command, sent by the purchase saga on PaymentSucceeded (O8).
public sealed record MarkOrderPaid(Guid OrderId);
