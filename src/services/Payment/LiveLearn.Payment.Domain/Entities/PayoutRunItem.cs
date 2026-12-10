using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Domain.Entities;


// One transfer to one tutor, covering all of the tutor's earnings in the run (D11). Its Id is the Stripe
// idempotency key and goes into the transfer's metadata, so a late retry can find the transfer first.
public sealed class PayoutRunItem : Entity<Guid>
{
    public Guid PayoutRunId { get; private set; }

    public Guid TutorId { get; private set; }

    // The sum of the covered earnings.
    public Money Amount { get; private set; } = null!;

    // The order lines whose earnings the transfer pays.
    public IReadOnlyList<Guid> OrderLineIds { get; private set; } = [];

    // Set once Stripe confirms the transfer.
    public string? StripeTransferId { get; private set; }

    public PayoutRunItemStatus Status { get; private set; }

    private PayoutRunItem() { }

    internal static PayoutRunItem Create(Guid payoutRunId, Guid tutorId, Money amount, IReadOnlyList<Guid> orderLineIds)
    {
        return new PayoutRunItem()
        {
            Id = Guid.NewGuid(),
            PayoutRunId = payoutRunId,
            TutorId = tutorId,
            Amount = amount,
            OrderLineIds = orderLineIds,
            Status = PayoutRunItemStatus.Pending,
        };
    }

    internal void MarkTransferred(string stripeTransferId)
    {
        Status = PayoutRunItemStatus.Transferred;
        StripeTransferId = stripeTransferId;
    }

    internal void MarkFailed() => Status = PayoutRunItemStatus.Failed;
}
