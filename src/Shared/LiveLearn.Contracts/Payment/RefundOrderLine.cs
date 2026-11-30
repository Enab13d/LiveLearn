namespace LiveLearn.Contracts.Payment;

// Command published by the Ordering saga, consumed only by Payment, to refund one line as compensation (e.g. its
// enrollment failed); no enrollment needed, otherwise the student's refund rules apply (D6).
public sealed record RefundOrderLine(
    Guid OrderId,
    Guid OrderLineId,
    string Reason
);
