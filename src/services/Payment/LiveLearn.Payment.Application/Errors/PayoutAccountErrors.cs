using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Errors;


public static class PayoutAccountErrors
{
    public static Error Rejected(string reason) =>
        Error.Unprocessable("PayoutAccountErrors.Rejected", $"The payment provider rejected the payout account request: {reason}");

    public static Error UnknownAccount(string accountId) =>
        Error.NotFound("PayoutAccountErrors.UnknownAccount", $"Payout account '{accountId}' doesn't exist at the payment provider.");
}
