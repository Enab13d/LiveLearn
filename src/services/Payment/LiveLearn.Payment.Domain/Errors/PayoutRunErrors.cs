using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Domain.Errors;


public static class PayoutRunErrors
{
    private static readonly string _prefix = nameof(PayoutRunErrors);

    public static Error InvalidPeriod => Error.Unprocessable($"{_prefix}.InvalidPeriod", "A payout period needs a year and a month from 1 to 12");

    public static Error ItemNotFound => Error.NotFound($"{_prefix}.ItemNotFound", "Payout run item was not found");
}
