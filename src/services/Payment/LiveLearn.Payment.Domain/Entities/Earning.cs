using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Domain.Entities;


// The tutor share of one paid order line (D13). Transitions that don't apply to the current status are
// no-ops, so a repeated call changes nothing.
public sealed class Earning : AggregateRoot<Guid>
{
    public Guid TutorId { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid OrderLineId { get; private set; }

    // The tutor share of the line price (D5).
    public Money Amount { get; private set; } = null!;

    // Copied from the line's snapshot, so the statement shows the rate the sale was made at (D5).
    public decimal TutorShareRate { get; private set; }

    // Copied from the payment; the earning is released only after it (D4).
    public DateTimeOffset RefundWindowEndsAt { get; private set; }

    public EarningStatus Status { get; private set; }

    // The payout run item that pays the earning; set from Allocated on, cleared when the allocation is
    // released.
    public Guid? PayoutRunItemId { get; private set; }

    private Earning() { }

    public static Earning Create(Guid tutorId, Guid orderId, Guid orderLineId, Money amount, decimal tutorShareRate, DateTimeOffset refundWindowEndsAt)
    {
        return new Earning()
        {
            Id = Guid.NewGuid(),
            TutorId = tutorId,
            OrderId = orderId,
            OrderLineId = orderLineId,
            Amount = amount,
            TutorShareRate = tutorShareRate,
            RefundWindowEndsAt = refundWindowEndsAt,
            Status = EarningStatus.Pending,
        };
    }

    // A refund request can only come inside the window, so the earning is still Pending.
    public void MarkRefundInProgress()
    {
        if (Status != EarningStatus.Pending) return;

        Status = EarningStatus.RefundInProgress;
    }

    // The refund was confirmed.
    public void Reverse()
    {
        if (Status != EarningStatus.RefundInProgress) return;

        Status = EarningStatus.Reversed;
    }

    // The refund failed before it was confirmed, so the money never left: the earning is owed again.
    public void CancelRefund()
    {
        if (Status != EarningStatus.RefundInProgress) return;

        Status = EarningStatus.Pending;
    }

    public void Release(DateTimeOffset now)
    {
        if (Status != EarningStatus.Pending || now < RefundWindowEndsAt) return;

        Status = EarningStatus.Available;
    }

    // Taken into a payout run's transfer (D11).
    public void Allocate(Guid payoutRunItemId)
    {
        if (Status != EarningStatus.Available) return;

        Status = EarningStatus.Allocated;
        PayoutRunItemId = payoutRunItemId;
    }

    // The item's transfer went through; final.
    public void MarkTransferred()
    {
        if (Status != EarningStatus.Allocated) return;

        Status = EarningStatus.Transferred;
    }

    // The item's transfer failed, so the earning rolls over to the next run.
    public void ReleaseAllocation()
    {
        if (Status != EarningStatus.Allocated) return;

        Status = EarningStatus.Available;
        PayoutRunItemId = null;
    }
}
