using MassTransit;

namespace LiveLearn.Ordering.Infrastructure.Sagas;

// Purchase saga instance (O8). Only the saga's own progress lives here; order data stays in Order and
// changes only through Application commands. Finalized instances are kept so late events still find them;
// the cleanup job ages them by the order's PlacedAt.
public sealed class PurchaseSagaState : SagaStateMachineInstance
{
    // The OrderId: every event the saga handles carries it.
    public Guid CorrelationId { get; set; }

    public string CurrentState { get; set; } = null!;

    // Token of the scheduled PaymentTimeout, so it can be unscheduled; null once it fired or was cancelled (C1).
    public Guid? PaymentTimeoutTokenId { get; set; }

    // xmin: the fallback check against two events overwriting each other's transition; under the outbox's
    // RepeatableRead the loser usually fails with Postgres 40001 first and is retried (see the definition).
    public uint Version { get; set; }
}
