using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Errors;


public static class PayoutAccountErrors
{
    // Our own request parameters, not the tutor's input, so Stripe's text is only logged by the adapter.
    public static readonly Error Rejected =
        Error.Unprocessable("PayoutAccountErrors.Rejected", "The payment provider couldn't set up the payout account. Contact support.");

    // The caller has no payout account yet: onboarding was never started.
    public static readonly Error NotStarted =
        Error.NotFound("PayoutAccountErrors.NotStarted", "You have no payout account yet. Set up payouts first.");

    public static Error NotFound(string accountId) =>
        Error.NotFound("PayoutAccountErrors.NotFound", $"No payout account is linked to Stripe account '{accountId}'.");

    public static Error UnknownAccount(string accountId) =>
        Error.NotFound("PayoutAccountErrors.UnknownAccount", $"Payout account '{accountId}' doesn't exist at the payment provider.");
}
