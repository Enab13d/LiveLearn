using LiveLearn.Contracts.Ordering;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Tells the student their order was cancelled.
internal sealed class OrderCancelledConsumer(ISender mediator, ILogger<OrderCancelledConsumer> logger)
    : IConsumer<OrderCancelled>
{
    public async Task Consume(ConsumeContext<OrderCancelled> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyOrderCancelledCommand(msg.OrderId, msg.StudentId), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(OrderCancelled), result.Errors);
        }
    }
}

internal sealed class OrderCancelledConsumerDefinition : ConsumerDefinition<OrderCancelledConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<OrderCancelledConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and skips.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
