namespace LiveLearn.Ordering.Infrastructure.Sagas;

// Scheduled by the purchase saga when the order is placed; fires only if no payment outcome arrived in time (O8, C1).
public sealed record PaymentTimeoutExpired(Guid OrderId);
