namespace LiveLearn.Payment.Application.Dto;


// Pending: inside the refund window. Available: released, not yet transferred. Transferred: paid out (D4).
public sealed record StatementTotalsDto(string Currency, decimal Pending, decimal Available, decimal Transferred);
