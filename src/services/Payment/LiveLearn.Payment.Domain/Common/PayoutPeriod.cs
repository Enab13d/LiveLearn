using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Errors;

namespace LiveLearn.Payment.Domain.Common;


// The calendar month a payout run pays out, written "2027-01"; one run per period (D11).
public sealed record PayoutPeriod
{
    public int Year { get; }
    public int Month { get; }

    private PayoutPeriod(int year, int month)
    {
        Year = year;
        Month = month;
    }

    public static Result<PayoutPeriod> Create(int year, int month)
    {
        if (year is < 1 or > 9999 || month is < 1 or > 12)
            return Result<PayoutPeriod>.Failure(PayoutRunErrors.InvalidPeriod);

        return new PayoutPeriod(year, month);
    }

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}
