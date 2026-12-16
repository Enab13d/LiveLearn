namespace LiveLearn.Payment.Application.Dto;


// RefundWindowEndsAt is null until the payment is paid. A student can request a line's refund while it
// is Paid and IsEnrolled and the window is open (D6); the refund request still enforces it.
public sealed record OrderPaymentDto(
    Guid OrderId,
    string Status,
    DateTimeOffset? RefundWindowEndsAt,
    IReadOnlyList<OrderPaymentLineDto> Lines
);
