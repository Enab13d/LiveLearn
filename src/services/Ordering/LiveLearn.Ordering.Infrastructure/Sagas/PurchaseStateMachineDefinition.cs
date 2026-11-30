using LiveLearn.Ordering.Infrastructure.Contexts;
using MassTransit;

namespace LiveLearn.Ordering.Infrastructure.Sagas;


// The saga endpoint runs through the EF inbox/outbox like every consumer (O10): its publishes and the
// scheduled timeout are staged and committed with the saga row, so nothing leaves if the save fails.
// Instances are never finalized, so late events still find them; the cleanup job removes them (O8).
internal sealed class PurchaseStateMachineDefinition : SagaDefinition<PurchaseSagaState>
{
    protected override void ConfigureSaga(
        IReceiveEndpointConfigurator endpointConfigurator,
        ISagaConfigurator<PurchaseSagaState> sagaConfigurator,
        IRegistrationContext context)
    {
        // Two events updating the same saga row at once: under the outbox's RepeatableRead the loser fails with
        // Postgres 40001 (a DbUpdateException, not DbUpdateConcurrencyException; xmin is the fallback check) and is
        // retried against fresh state. A future exception filter must keep 40001 retryable.
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
