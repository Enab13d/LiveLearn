using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Errors;


public static class PlatformPayoutErrors
{
    public static Error Rejected(string reason) =>
        Error.Unprocessable("PlatformPayoutErrors.Rejected", $"The payment provider rejected the platform payout: {reason}");

    public static Error UnknownPayout(string payoutId) =>
        Error.NotFound("PlatformPayoutErrors.UnknownPayout", $"Payout '{payoutId}' doesn't exist.");
}
