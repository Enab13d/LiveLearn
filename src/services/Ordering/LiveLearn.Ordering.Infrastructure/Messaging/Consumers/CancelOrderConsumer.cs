using LiveLearn.Ordering.Application.Commands;
using LiveLearn.Ordering.Application.Messages;
using LiveLearn.Ordering.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Ordering.Infrastructure.Messaging.Consumers;


// Purchase saga step (O8): cancels the order (restoring the cart, O7) and replies with the student and reason.
internal sealed class CancelOrderConsumer(ISender mediator, ILogger<CancelOrderConsumer> logger) : IConsumer<CancelOrder>
{
    public async Task Consume(ConsumeContext<CancelOrder> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(CancelOrder), msg);

        var result = await mediator.Send(new CancelOrderCommand(msg.OrderId), context.CancellationToken);

        if (!result.IsSuccess)
        {
            // A business error (e.g. an unknown order) is acknowledged without a reply, so the saga waits;
            // logged as an error because the purchase is stuck until someone looks at it.
            logger.LogError(
                "Failed to process message {messageName}, the purchase saga is stuck. Errors: {@errors}",
                nameof(CancelOrder), result.Errors);
            return;
        }

        await context.Publish(
            new OrderCancellationRecorded(msg.OrderId, result.Value, msg.Reason), context.CancellationToken);

        logger.LogInformation(
            "Successfully processed message {messageName}",
            nameof(CancelOrder));
    }
}

internal sealed class CancelOrderConsumerDefinition : ConsumerDefinition<CancelOrderConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CancelOrderConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // An Order.Version conflict with a concurrent change to the same order is retried against fresh state.
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
