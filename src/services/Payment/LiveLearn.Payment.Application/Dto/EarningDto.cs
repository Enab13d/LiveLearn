namespace LiveLearn.Payment.Application.Dto;


public sealed record EarningDto(
    Guid Id,
    Guid OrderId,
    Guid OrderLineId,
    decimal Amount,
    string Currency,
    decimal TutorShareRate,
    DateTimeOffset RefundWindowEndsAt,
    string Status);
