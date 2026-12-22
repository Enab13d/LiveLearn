using LiveLearn.Contracts.Payment;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Tells the tutor their payout account's new status (action required when Restricted).
internal sealed class TutorPayoutAccountStatusChangedConsumer(ISender mediator, ILogger<TutorPayoutAccountStatusChangedConsumer> logger)
    : IConsumer<TutorPayoutAccountStatusChanged>
{
    public async Task Consume(ConsumeContext<TutorPayoutAccountStatusChanged> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyPayoutAccountStatusChangedCommand(msg.TutorId, msg.Status, msg.OccurredOn), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(TutorPayoutAccountStatusChanged), result.Errors);
        }
    }
}

internal sealed class TutorPayoutAccountStatusChangedConsumerDefinition : ConsumerDefinition<TutorPayoutAccountStatusChangedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<TutorPayoutAccountStatusChangedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and skips.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
