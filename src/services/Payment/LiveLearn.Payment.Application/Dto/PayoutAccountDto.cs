namespace LiveLearn.Payment.Application.Dto;


// DisplayLabel is null until Stripe exposes a payout bank account to show (D3).
public sealed record PayoutAccountDto(string Status, string? DisplayLabel);
