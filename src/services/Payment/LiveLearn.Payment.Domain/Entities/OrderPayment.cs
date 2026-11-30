using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Domain.Errors;

namespace LiveLearn.Payment.Domain.Entities;


// One payment per order: one Checkout Session, one charge (D1, D13).
public sealed class OrderPayment : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }

    public Guid StudentId { get; private set; }

    public OrderPaymentStatus Status { get; private set; }

    public Money Total { get; private set; } = null!;

    // Fixes the Checkout Session's expiry, so a retried create sends the same parameters under its
    // idempotency key (D14).
    public DateTimeOffset CreatedAt { get; private set; }

    public string? CheckoutSessionId { get; private set; }

    public string? CheckoutUrl { get; private set; }

    public string? ChargeId { get; private set; }

    // Stripe's fee for the charge; LiveLearn pays it in full (D5).
    public Money? Fee { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    // PaidAt + the refund window, snapshotted so a later option change never moves it (D6).
    public DateTimeOffset? RefundWindowEndsAt { get; private set; }

    // Optimistic concurrency token for the whole aggregate: every state change, including one that touches
    // only a line, bumps it, so concurrent line refunds conflict instead of each recomputing Status against
    // a stale view of the other lines, or both requesting the same line's refund (D9).
    public long Version { get; private set; }

    private readonly List<OrderPaymentLine> _lines = [];

    public IReadOnlyCollection<OrderPaymentLine> Lines => _lines.AsReadOnly();

    private OrderPayment() { }

    public static Result<OrderPayment> Create(Guid orderId, Guid studentId, IReadOnlyCollection<OrderPaymentLineRequest> lines, decimal tutorShareRate, DateTimeOffset createdAt)
    {
        if (lines.Count == 0)
            return Result<OrderPayment>.Failure(OrderPaymentErrors.NoLines);

        var payment = new OrderPayment()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            StudentId = studentId,
            Status = OrderPaymentStatus.AwaitingPayment,
            CreatedAt = createdAt,
        };

        foreach (var line in lines)
        {
            var price = Money.Create(line.Price, line.Currency);
            if (!price.IsSuccess)
                return Result<OrderPayment>.Failure(price.Errors);

            if (price.Value.Amount <= 0)
                return Result<OrderPayment>.Failure(OrderPaymentErrors.NonPositivePrice);

            payment._lines.Add(OrderPaymentLine.Create(payment.Id, line.OrderLineId, line.CourseId, line.TutorId, line.CourseTitle, price.Value, tutorShareRate));
        }

        // Money supports USD only, so all lines share one currency and the sum can't mix currencies.
        payment.Total = payment._lines.Skip(1).Aggregate(payment._lines[0].Price, (sum, e) => sum + e.Price);

        payment.RaiseDomainEvent(new OrderPaymentCreatedDomainEvent(payment.Id, payment.OrderId));

        return payment;
    }

    // The session is created once (idempotency key OrderId); a redelivered attach changes nothing.
    public void AttachCheckoutSession(string sessionId, string url)
    {
        if (Status != OrderPaymentStatus.AwaitingPayment || CheckoutSessionId is not null) return;

        CheckoutSessionId = sessionId;
        CheckoutUrl = url;
        Version++;
    }

    // Only before a session exists: once the student can pay, the outcome comes from Stripe (paid / expired).
    public void Reject(string reason, DateTimeOffset rejectedAt)
    {
        if (Status != OrderPaymentStatus.AwaitingPayment || CheckoutSessionId is not null) return;

        Status = OrderPaymentStatus.Rejected;
        Version++;

        RaiseDomainEvent(new OrderPaymentRejectedDomainEvent(Id, OrderId, reason, rejectedAt));
    }

    public void MarkPaid(string chargeId, Money fee, DateTimeOffset paidAt, TimeSpan refundWindow)
    {
        if (Status != OrderPaymentStatus.AwaitingPayment) return;

        Status = OrderPaymentStatus.Paid;
        ChargeId = chargeId;
        Fee = fee;
        PaidAt = paidAt;
        RefundWindowEndsAt = paidAt + refundWindow;

        foreach (var line in _lines)
            line.MarkPaid();

        Version++;

        var paidLines = _lines.Select(e => new PaidLine(e.OrderLineId, e.TutorId, e.Price, e.TutorShareRate)).ToList();

        RaiseDomainEvent(new OrderPaymentPaidDomainEvent(Id, OrderId, Total, fee, paidLines, paidAt, RefundWindowEndsAt.Value));
    }

    public void Expire(DateTimeOffset expiredAt)
    {
        if (Status != OrderPaymentStatus.AwaitingPayment) return;

        Status = OrderPaymentStatus.Expired;
        Version++;

        RaiseDomainEvent(new OrderPaymentExpiredDomainEvent(Id, OrderId, expiredAt));
    }

    // From Ordering's OrderLineEnrolled; only unlocks the student's refund request, so a redelivery is a no-op (D6).
    public Result MarkLineEnrolled(Guid orderLineId)
    {
        var line = _lines.FirstOrDefault(e => e.OrderLineId == orderLineId);
        if (line is null) return Result.Failure(OrderPaymentErrors.LineNotFound);

        if (line.IsEnrolled) return Result.Success();

        line.MarkEnrolled();
        Version++;

        return Result.Success();
    }

    // By the student (needs an enrolled line) or by the saga as compensation; same window either way (D6).
    // Not a no-op when repeated: a second request is a conflict, and the refund is issued only once.
    public Result RequestLineRefund(Guid orderLineId, bool byStudent, DateTimeOffset now)
    {
        var line = _lines.FirstOrDefault(e => e.OrderLineId == orderLineId);
        if (line is null) return Result.Failure(OrderPaymentErrors.LineNotFound);

        if (line.Status == OrderPaymentLineStatus.AwaitingPayment)
            return Result.Failure(OrderPaymentErrors.LineNotPaid);

        if (line.Status != OrderPaymentLineStatus.Paid)
            return Result.Failure(OrderPaymentErrors.RefundAlreadyRequested);

        // A Paid line means the payment is paid, so the window is set.
        if (now >= RefundWindowEndsAt!.Value)
            return Result.Failure(OrderPaymentErrors.RefundWindowClosed);

        if (byStudent && !line.IsEnrolled)
            return Result.Failure(OrderPaymentErrors.LineNotEnrolled);

        line.MarkRefundRequested();
        Version++;

        RaiseDomainEvent(new LineRefundRequestedDomainEvent(Id, OrderId, orderLineId, now));

        return Result.Success();
    }

    // Stripe reported the refund succeeded; repeated or late (after a failure) reports are no-ops.
    public Result MarkLineRefunded(Guid orderLineId, string refundId, DateTimeOffset refundedAt)
    {
        var line = _lines.FirstOrDefault(e => e.OrderLineId == orderLineId);
        if (line is null) return Result.Failure(OrderPaymentErrors.LineNotFound);

        if (line.Status != OrderPaymentLineStatus.RefundRequested) return Result.Success();

        line.MarkRefunded(refundId);
        RecomputeRefundStatus();
        Version++;

        RaiseDomainEvent(new LineRefundedDomainEvent(Id, OrderId, orderLineId, line.CourseId, StudentId, line.Price, refundedAt));

        return Result.Success();
    }

    // Stripe reported the refund failed or canceled, before or after it succeeded; final (D6).
    public Result MarkLineRefundFailed(Guid orderLineId, DateTimeOffset failedAt)
    {
        var line = _lines.FirstOrDefault(e => e.OrderLineId == orderLineId);
        if (line is null) return Result.Failure(OrderPaymentErrors.LineNotFound);

        if (line.Status is not (OrderPaymentLineStatus.RefundRequested or OrderPaymentLineStatus.Refunded))
            return Result.Success();

        var wasConfirmed = line.Status == OrderPaymentLineStatus.Refunded;

        line.MarkRefundFailed();
        RecomputeRefundStatus();
        Version++;

        RaiseDomainEvent(new LineRefundFailedDomainEvent(Id, OrderId, orderLineId, line.CourseId, StudentId, line.Price, wasConfirmed, failedAt));

        return Result.Success();
    }

    // Only lines whose money went back count; a failed refund is not a refund.
    private void RecomputeRefundStatus()
    {
        var refunded = _lines.Count(e => e.Status == OrderPaymentLineStatus.Refunded);

        Status = refunded == 0 ? OrderPaymentStatus.Paid
            : refunded == _lines.Count ? OrderPaymentStatus.Refunded
            : OrderPaymentStatus.PartiallyRefunded;
    }
}
