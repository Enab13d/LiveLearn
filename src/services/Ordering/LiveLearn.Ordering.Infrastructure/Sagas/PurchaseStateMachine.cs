using LiveLearn.Contracts.Ordering;
using LiveLearn.Contracts.Payment;
using LiveLearn.Ordering.Application.Messages;
using MassTransit;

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

    public State Cancelling { get; private set; } = null!;

    public State Cancelled { get; private set; } = null!;

    public Event<OrderPlaced> OrderPlaced { get; private set; } = null!;

    public Event<PaymentSucceeded> PaymentSucceeded { get; private set; } = null!;

    public Event<PaymentExpired> PaymentExpired { get; private set; } = null!;

    public Event<PaymentRequestRejected> PaymentRequestRejected { get; private set; } = null!;

    public Event<OrderCancellationRecorded> OrderCancellationRecorded { get; private set; } = null!;

    public Schedule<PurchaseSagaState, PaymentTimeoutExpired> PaymentTimeout { get; private set; } = null!;

    public PurchaseStateMachine(TimeProvider timeProvider)
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderPlaced, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentSucceeded, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentExpired, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentRequestRejected, e => e.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => OrderCancellationRecorded, e => e.CorrelateById(ctx => ctx.Message.OrderId));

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

        During(Cancelling,
            When(OrderCancellationRecorded)
                .Publish(ctx => new OrderCancelled(ctx.Message.OrderId, ctx.Message.StudentId, ctx.Message.Reason, timeProvider.GetUtcNow()))
                .TransitionTo(Cancelled));
    }
}
