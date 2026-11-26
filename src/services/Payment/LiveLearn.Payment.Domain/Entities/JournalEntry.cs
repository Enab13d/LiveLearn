using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Domain.Entities;


// One business event in the double-entry ledger (D8): append-only, its lines sum to zero per currency.
// The factories are the only place the postings are defined. SourceRef identifies the event, and its
// unique index makes recording the same event twice impossible.
public sealed class JournalEntry : AggregateRoot<Guid>
{
    public JournalEntryType Type { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string SourceRef { get; private set; } = null!;

    private readonly List<JournalLine> _lines = [];

    public IReadOnlyCollection<JournalLine> Lines => _lines.AsReadOnly();

    private JournalEntry() { }

    // Dr PspClearing (net) + Dr PspFees (fee) / per line: Cr TutorPayable:Pending (tutor share) +
    // Cr PlatformRevenue (platform share).
    public static JournalEntry ForSale(Guid orderId, Money net, Money fee, IReadOnlyCollection<SaleLineShares> lines, DateTimeOffset occurredAt)
    {
        var entry = New(JournalEntryType.Sale, $"sale:{orderId}", occurredAt);

        entry.Post(LedgerAccount.PspClearing, net, orderId, orderLineId: null);
        entry.Post(LedgerAccount.PspFees, fee, orderId, orderLineId: null);
        foreach (var line in lines)
        {
            entry.Post(LedgerAccount.TutorPayablePending(line.TutorId), -line.TutorShare, orderId, line.OrderLineId);
            entry.Post(LedgerAccount.PlatformRevenue, -line.PlatformShare, orderId, line.OrderLineId);
        }

        return entry.EnsureBalanced();
    }

    // Dr TutorPayable:Pending (tutor share) + Dr PlatformRevenue (platform share) / Cr PspClearing (line
    // price). The Stripe fee is not returned and stays a platform expense (D4).
    public static JournalEntry ForRefund(Guid orderId, SaleLineShares line, DateTimeOffset occurredAt)
    {
        var entry = New(JournalEntryType.Refund, $"refund:{line.OrderLineId}", occurredAt);

        entry.Post(LedgerAccount.TutorPayablePending(line.TutorId), line.TutorShare, orderId, line.OrderLineId);
        entry.Post(LedgerAccount.PlatformRevenue, line.PlatformShare, orderId, line.OrderLineId);
        entry.Post(LedgerAccount.PspClearing, -(line.TutorShare + line.PlatformShare), orderId, line.OrderLineId);

        return entry.EnsureBalanced();
    }

    // Stripe returned a failed refund to the platform balance; the money is owed to the student
    // (D6): Dr PspClearing / Cr RefundPayable (line price). The tutor share is not restored.
    public static JournalEntry ForRefundFailed(Guid orderId, Guid orderLineId, Guid studentId, Money linePrice, DateTimeOffset occurredAt)
    {
        var entry = New(JournalEntryType.RefundFailed, $"refund-failed:{orderLineId}", occurredAt);

        entry.Post(LedgerAccount.PspClearing, linePrice, orderId, orderLineId);
        entry.Post(LedgerAccount.RefundPayable(studentId), -linePrice, orderId, orderLineId);

        return entry.EnsureBalanced();
    }

    // The refund window closed (D4): Dr TutorPayable:Pending / Cr TutorPayable:Available.
    public static JournalEntry ForRelease(Guid earningId, Guid tutorId, Guid orderId, Guid orderLineId, Money amount, DateTimeOffset occurredAt)
    {
        var entry = New(JournalEntryType.Release, $"release:{earningId}", occurredAt);

        entry.Post(LedgerAccount.TutorPayablePending(tutorId), amount, orderId, orderLineId);
        entry.Post(LedgerAccount.TutorPayableAvailable(tutorId), -amount, orderId, orderLineId);

        return entry.EnsureBalanced();
    }

    private static JournalEntry New(JournalEntryType type, string sourceRef, DateTimeOffset occurredAt) => new()
    {
        Id = Guid.NewGuid(),
        Type = type,
        SourceRef = sourceRef,
        OccurredAt = occurredAt,
    };

    // Debits are positive amounts, credits negative.
    private void Post(LedgerAccount account, Money amount, Guid? orderId, Guid? orderLineId) =>
        _lines.Add(JournalLine.Create(Id, account, amount, orderId, orderLineId));

    // An unbalanced entry means the caller passed inconsistent amounts (e.g. net + fee != the sum of the
    // shares): a programming error, not a business one, so it throws like Money's currency check.
    private JournalEntry EnsureBalanced()
    {
        var unbalanced = _lines
            .GroupBy(l => l.Amount.Currency)
            .FirstOrDefault(g => g.Sum(l => l.Amount.Amount) != 0);

        if (unbalanced is not null)
            throw new InvalidOperationException(
                $"Journal entry {SourceRef} does not balance in {unbalanced.Key}: off by {unbalanced.Sum(l => l.Amount.Amount)}.");

        return this;
    }
}
