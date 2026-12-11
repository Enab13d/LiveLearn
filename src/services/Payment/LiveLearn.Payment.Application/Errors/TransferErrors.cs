using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Errors;


public static class TransferErrors
{
    public static Error Rejected(string reason) =>
        Error.Unprocessable("TransferErrors.Rejected", $"The payment provider rejected the transfer: {reason}");
}
