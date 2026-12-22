using System.Globalization;

namespace LiveLearn.Notification.Application.Commands;


// Payment's payout periods are months as "2027-01".
internal static class PayoutPeriod
{
    // "2027-01" → "January 2027"; an unexpected format is shown as it came.
    public static string ToMonthName(string period)
        => DateTime.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
            : period;
}
