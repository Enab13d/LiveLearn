using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Application.Messages;
using LiveLearn.Payment.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Infrastructure.Messaging.Consumers;


internal sealed class ExecuteTransferConsumer(ISender mediator, ILogger<ExecuteTransferConsumer> logger)
    : IConsumer<ExecuteTransfer>
{
    public async Task Consume(ConsumeContext<ExecuteTransfer> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(ExecuteTransfer), msg);

        var result = await mediator.Send(new ExecuteTransferCommand(msg.PayoutRunItemId), context.CancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Successfully processed message {messageName}",
                nameof(ExecuteTransfer));
            return;
        }

        // Acknowledged, not retried: a business failure won't change on redelivery.
        logger.LogWarning(
            "Failed to process message {messageName}. Errors: {@errors}",
            nameof(ExecuteTransfer), result.Errors);
    }
}

internal sealed class ExecuteTransferConsumerDefinition : ConsumerDefinition<ExecuteTransferConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<ExecuteTransferConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // every transfer of a run bumps the run's Version (D9), so one at a time per instance keeps them from
        // colliding; a monthly batch doesn't need the speed, and it stays under Stripe's rate limit
        endpointConfigurator.ConcurrentMessageLimit = 1;
        // transient Stripe errors (network, 409, 429) and Version conflicts between instances are retried; the
        // idempotency key keeps a retried create from making a second transfer (D14)
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
