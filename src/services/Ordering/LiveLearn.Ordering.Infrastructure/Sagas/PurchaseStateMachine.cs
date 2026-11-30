using LiveLearn.Contracts.Enrollment;
using LiveLearn.Contracts.Ordering;
using LiveLearn.Contracts.Payment;
using LiveLearn.Ordering.Application.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Ordering.Infrastructure.Sagas;

// Purchase saga (O8): only reacts to events, publishes through the outbox and transitions. It never
// queries or calls MediatR; order changes happen in the step consumers it publishes commands to.
internal sealed class PurchaseStateMachine : MassTransitStateMachine<PurchaseSagaState>
{
    // Outlasts the Checkout Session's expiry, so PaymentExpired normally comes first; the timeout only
    // covers a payment outcome that never arrives.
    private static readonly TimeSpan PaymentTimeoutDelay = TimeSpan.FromMinutes(75);

    // Money supports USD only (D8).
    private const string Currency = "USD";

    public State AwaitingPayment { get; private set; } = null!;

    public State MarkingPaid { get; private set; } = null!;

    public State Enrolling { get; private set; } = null!;

    public State Settled { get; private set; } = null!;

    public State Cancelling { get; private set; } = null!;

    public State Cancelled { get; private set; } = null!;

    public Event<OrderPlaced> OrderPlaced { get; private set; } = null!;

    public Event<PaymentSucceeded> PaymentSucceeded { get; private set; } = null!;

    public Event<PaymentExpired> PaymentExpired { get; private set; } = null!;

    public Event<PaymentRequestRejected> PaymentRequestRejected { get; private set; } = null!;

    public Event<OrderCancellationRecorded> OrderCancellationRecorded { get; private set; } = null!;

    public Event<OrderMarkedPaid> OrderMarkedPaid { get; private set; } = null!;

    public Event<StudentEnrolled> StudentEnrolled { get; private set; } = null!;

    public Event<EnrollmentFailedEvent> EnrollmentFailed { get; private set; } = null!;

    public Event<LineOutcomeRecorded> LineOutcomeRecorded { get; private set; } = null!;

    public Schedule<PurchaseSagaState, PaymentTimeoutExpired> PaymentTimeout { get; private set; } = null!;

    public PurchaseStateMachine(TimeProvider timeProvider, ILogger<PurchaseStateMachine> logger)
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderPlaced, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentSucceeded, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentExpired, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentRequestRejected, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => OrderCancellationRecorded, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => OrderMarkedPaid, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => StudentEnrolled, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => EnrollmentFailed, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => LineOutcomeRecorded, e => e.CorrelateById(ctx => ctx.Message.OrderId));

        // The token lives in PaymentTimeoutTokenId, so the timeout correlates to this instance and can be unscheduled (C1).
        Schedule(() => PaymentTimeout, x => x.PaymentTimeoutTokenId, s =>
        {
            s.Delay = PaymentTimeoutDelay;
            s.Received = e => e.CorrelateById(ctx => ctx.Message.OrderId);
        });

        Initially(
            When(OrderPlaced)
                .Publish(ctx => new RequestPayment(
                    ctx.Message.OrderId,
                    ctx.Message.StudentId,
                    ctx.Message.Lines
                        .Select(e => new RequestPaymentLine(e.OrderLineId, e.CourseId, e.TutorId, e.CourseTitle, e.Price, Currency))
                        .ToList()))
                .Schedule(PaymentTimeout, ctx => new PaymentTimeoutExpired(ctx.Message.OrderId))
                .TransitionTo(AwaitingPayment));

        During(AwaitingPayment,
            When(PaymentSucceeded)
                .Unschedule(PaymentTimeout)
                .Publish(ctx => new MarkOrderPaid(ctx.Message.OrderId))
                .TransitionTo(MarkingPaid),
            When(PaymentExpired)
                .Unschedule(PaymentTimeout)
                .Publish(ctx => new CancelOrder(ctx.Message.OrderId, "PaymentExpired"))
                .TransitionTo(Cancelling),
            When(PaymentRequestRejected)
                .Unschedule(PaymentTimeout)
                .Publish(ctx => new CancelOrder(ctx.Message.OrderId, ctx.Message.Reason))
                .TransitionTo(Cancelling),
            // The fired timeout clears its own token, so there is nothing to unschedule.
            When(PaymentTimeout.Received)
                .Publish(ctx => new CancelOrder(ctx.Message.OrderId, "PaymentTimeout"))
                .TransitionTo(Cancelling));

        During(MarkingPaid,
            When(OrderMarkedPaid)
                .ThenAsync(async ctx =>
                {
                    foreach (var line in ctx.Message.Lines)
                        await ctx.Publish(new EnrollStudent(ctx.Message.OrderId, line.OrderLineId, line.StudentId, line.CourseId), ctx.CancellationToken);
                })
                .TransitionTo(Enrolling));

        // Each line's outcome is recorded on the order first; the order, not the saga, knows when all are final.
        During(Enrolling,
            When(StudentEnrolled)
                .Publish(ctx => new RecordLineEnrolled(ctx.Message.OrderId, ctx.Message.OrderLineId)),
            // Reason is Enrollment's error code: non-empty and well within RefundOrderLine's 500 limit (O12).
            When(EnrollmentFailed)
                .Publish(ctx => new RecordLineEnrollmentFailed(ctx.Message.OrderId, ctx.Message.OrderLineId))
                .Publish(ctx => new RefundOrderLine(ctx.Message.OrderId, ctx.Message.OrderLineId, ctx.Message.Reason)),
            When(LineOutcomeRecorded, ctx => ctx.Message.IsSettled)
                .Publish(ctx => new OrderSettled(ctx.Message.OrderId, ctx.Message.StudentId, timeProvider.GetUtcNow()))
                .TransitionTo(Settled));

        During(Cancelling,
            When(OrderCancellationRecorded)
                .Publish(ctx => new OrderCancelled(ctx.Message.OrderId, ctx.Message.StudentId, ctx.Message.Reason, timeProvider.GetUtcNow()))
                .TransitionTo(Cancelled));

        // The student paid after the order was cancelled (e.g. a Checkout Session completed just as it expired):
        // the money goes back line by line, and the state stays as it is (O8).
        During(Cancelling, Cancelled,
            When(PaymentSucceeded)
                .ThenAsync(async ctx =>
                {
                    logger.LogError("ALERT: late payment for cancelled order {OrderId}; refunding {LineCount} lines",
                        ctx.Message.OrderId, ctx.Message.OrderLineIds.Count);

                    foreach (var orderLineId in ctx.Message.OrderLineIds)
                        await ctx.Publish(new RefundOrderLine(ctx.Message.OrderId, orderLineId, "LatePayment"), ctx.CancellationToken);
                }));
    }
}
