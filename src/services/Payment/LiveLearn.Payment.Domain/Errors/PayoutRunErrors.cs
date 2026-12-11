using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Domain.Errors;


public static class PayoutRunErrors
{
    private static readonly string _prefix = nameof(PayoutRunErrors);

    public static Error InvalidPeriod => Error.Unprocessable($"{_prefix}.InvalidPeriod", "A payout period needs a year and a month from 1 to 12");

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Payout run was not found");

    public static Error NotCompleted => Error.Conflict($"{_prefix}.NotCompleted", "The platform payout is due only once the payout run is completed");

    public static Error ItemNotFound => Error.NotFound($"{_prefix}.ItemNotFound", "Payout run item was not found");
}
