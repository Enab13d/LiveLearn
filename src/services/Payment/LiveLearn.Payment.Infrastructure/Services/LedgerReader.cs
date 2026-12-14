using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Services;


// Reads the committed journal lines (D8). Lines are signed — assets positive, liabilities and income
// negative — so the free cash is one sum.
internal sealed class LedgerReader(ReadDbContext dbContext) : ILedgerReader
{
    // USD only (D1).
    private const string Currency = "USD";

    // Prefixes of the per-party liability accounts (LedgerAccount.TutorPayablePending / TutorPayableAvailable,
    // LedgerAccount.RefundPayable).
    private const string TutorPayablePrefix = "TutorPayable:";
    private const string RefundPayablePrefix = "RefundPayable:";

    public async Task<Money> GetPlatformFreeCashAsync(CancellationToken ct)
    {
        var pspClearing = LedgerAccount.PspClearing.Code;
        var platformRevenue = LedgerAccount.PlatformRevenue.Code;

        // A refund inside the window returns the whole line price, so the platform share of a line not yet
        // released (or with a refund under way) is held back too. Its PlatformRevenue line is a credit.
        var pending = nameof(EarningStatus.Pending);
        var refundInProgress = nameof(EarningStatus.RefundInProgress);
        var linesInWindow = dbContext.Earnings
            .Where(e => e.Status == pending || e.Status == refundInProgress)
            .Select(e => (Guid?)e.OrderLineId);

        var freeCash = await dbContext.JournalLines
            .Where(e => e.AccountCode == pspClearing
                || e.AccountCode.StartsWith(TutorPayablePrefix)
                || e.AccountCode.StartsWith(RefundPayablePrefix)
                || (e.AccountCode == platformRevenue && linesInWindow.Contains(e.OrderLineId)))
            .SumAsync(e => e.Amount, ct);

        return Money.Create(freeCash, Currency).Value;
    }

    public async Task<Money> GetPspClearingAsync(CancellationToken ct)
    {
        var pspClearing = LedgerAccount.PspClearing.Code;

        var balance = await dbContext.JournalLines
            .Where(e => e.AccountCode == pspClearing)
            .SumAsync(e => e.Amount, ct);

        return Money.Create(balance, Currency).Value;
    }
}
