using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Domain.Errors;

namespace LiveLearn.Payment.Domain.Entities;


// The monthly payout of every Available earning, one transfer per tutor (D11, D13). Its Id is the run's
// correlation key (C1).
public sealed class PayoutRun : AggregateRoot<Guid>
{
    // Unique, so a period is paid out at most once and a re-run is a no-op.
    public PayoutPeriod Period { get; private set; } = null!;

    public PayoutRunStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Optimistic concurrency token for the whole aggregate: every state change, including one that touches
    // only an item, bumps it, so two transfers finishing at once can't both miss the last Pending item and
    // leave the run Started (D9).
    public long Version { get; private set; }

    // LiveLearn's commission paid out to its bank once the run is Completed (D4). Set once, so every retry of
    // the payout sends the same amount under its idempotency key; zero or less means nothing is paid.
    public Money? PlatformPayoutAmount { get; private set; }

    private readonly List<PayoutRunItem> _items = [];

    public IReadOnlyCollection<PayoutRunItem> Items => _items.AsReadOnly();

    private PayoutRun() { }

    // The whole run is aborted when the platform's available balance doesn't cover it; an aborted run has no
    // items, so its earnings stay Available (D11). A run without earnings has nothing to wait for and is
    // Completed at once.
    public static PayoutRun Create(PayoutPeriod period, IReadOnlyCollection<PayoutRunEarning> earnings, Money availableBalance, DateTimeOffset createdAt)
    {
        var run = new PayoutRun()
        {
            Id = Guid.NewGuid(),
            Period = period,
            CreatedAt = createdAt,
        };

        if (earnings.Count == 0)
        {
            run.Status = PayoutRunStatus.Completed;
            return run;
        }

        // Money supports USD only, so all earnings share one currency.
        var total = earnings.Skip(1).Aggregate(earnings.First().Amount, (sum, e) => sum + e.Amount);

        if ((availableBalance - total).Amount < 0)
        {
            run.Status = PayoutRunStatus.Aborted;
            run.RaiseDomainEvent(new PayoutRunAbortedDomainEvent(run.Id, period, total, availableBalance, createdAt));
            return run;
        }

        run.Status = PayoutRunStatus.Started;

        foreach (var tutorEarnings in earnings.GroupBy(e => e.TutorId))
        {
            var amount = tutorEarnings.Skip(1).Aggregate(tutorEarnings.First().Amount, (sum, e) => sum + e.Amount);

            run._items.Add(PayoutRunItem.Create(run.Id, tutorEarnings.Key, amount, tutorEarnings.Select(e => e.OrderLineId).ToList()));
        }

        run.RaiseDomainEvent(new PayoutRunStartedDomainEvent(run.Id, run._items.Select(e => e.Id).ToList(), createdAt));

        return run;
    }

    // Stripe confirmed the transfer; a repeated report is a no-op. The event settles the item's earnings, posts
    // the transfer and tells the tutor (D8, D10).
    public Result MarkItemTransferred(Guid itemId, string stripeTransferId, DateTimeOffset transferredAt)
    {
        var item = _items.FirstOrDefault(e => e.Id == itemId);
        if (item is null) return Result.Failure(PayoutRunErrors.ItemNotFound);

        if (item.Status != PayoutRunItemStatus.Pending) return Result.Success();

        item.MarkTransferred(stripeTransferId);
        CompleteIfSettled();
        Version++;

        RaiseDomainEvent(new PayoutRunItemTransferredDomainEvent(Id, item.Id, item.TutorId, Period, item.Amount, transferredAt));

        return Result.Success();
    }

    // Stripe refused the transfer; a repeated report is a no-op. The event returns the item's earnings to
    // Available, so they roll over to the next run (D11).
    public Result MarkItemFailed(Guid itemId, DateTimeOffset failedAt)
    {
        var item = _items.FirstOrDefault(e => e.Id == itemId);
        if (item is null) return Result.Failure(PayoutRunErrors.ItemNotFound);

        if (item.Status != PayoutRunItemStatus.Pending) return Result.Success();

        item.MarkFailed();
        CompleteIfSettled();
        Version++;

        RaiseDomainEvent(new PayoutRunItemFailedDomainEvent(Id, item.Id, item.TutorId, failedAt));

        return Result.Success();
    }

    // The run is Completed, so the month's commission is due (D4): the free cash in the ledger, capped at what
    // Stripe can pay out now. A second call keeps the first amount.
    public Result SetPlatformPayoutAmount(Money freeCash, Money availableBalance)
    {
        if (Status != PayoutRunStatus.Completed) return Result.Failure(PayoutRunErrors.NotCompleted);

        if (PlatformPayoutAmount is not null) return Result.Success();

        PlatformPayoutAmount = (freeCash - availableBalance).Amount > 0 ? availableBalance : freeCash;
        Version++;

        RaiseDomainEvent(new PlatformCommissionDueDomainEvent(Id));

        return Result.Success();
    }

    private void CompleteIfSettled()
    {
        if (_items.All(e => e.Status != PayoutRunItemStatus.Pending))
            Status = PayoutRunStatus.Completed;
    }
}
