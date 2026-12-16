namespace LiveLearn.Payment.Application.Dto;


public sealed record OrderPaymentLineDto(Guid OrderLineId, string Status, bool IsEnrolled);
