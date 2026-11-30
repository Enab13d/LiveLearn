using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Domain.Entities;


// A tutor's Stripe connected account (D2, D3). LiveLearn keeps only the account ID, the mapped status and a
// display label; the status always comes from a fresh read of the Stripe account, never from the return page.
public sealed class PayoutAccount : AggregateRoot<Guid>
{
    public Guid TutorId { get; private set; }

    public string StripeAccountId { get; private set; } = null!;

    public PayoutAccountStatus Status { get; private set; }

    // e.g. "Bank •••• 6789"; null until a payout method is on file.
    public string? DisplayLabel { get; private set; }

    private PayoutAccount() { }

    // Created together with the Stripe account, before the tutor has submitted anything.
    public static PayoutAccount Create(Guid tutorId, string stripeAccountId)
    {
        return new PayoutAccount()
        {
            Id = Guid.NewGuid(),
            TutorId = tutorId,
            StripeAccountId = stripeAccountId,
            Status = PayoutAccountStatus.NotStarted,
        };
    }

    // Applies a fresh read of the Stripe account. The label follows silently; only a status change is an
    // event, so a repeated sync publishes nothing (D3).
    public void UpdateStatus(PayoutAccountStatus status, string? displayLabel, DateTimeOffset changedAt)
    {
        // NotStarted only means "never synced"; a Stripe read can't map to it, so it is never applied.
        if (status == PayoutAccountStatus.NotStarted) return;

        DisplayLabel = displayLabel;

        if (status == Status) return;

        Status = status;
        RaiseDomainEvent(new PayoutAccountStatusChangedDomainEvent(Id, TutorId, status, changedAt));
    }
}
