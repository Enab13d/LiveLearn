using LiveLearn.Contracts.Payment;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Tells the tutor a payout run sent their earnings.
internal sealed class TutorTransferCompletedConsumer(ISender mediator, ILogger<TutorTransferCompletedConsumer> logger)
    : IConsumer<TutorTransferCompleted>
{
    public async Task Consume(ConsumeContext<TutorTransferCompleted> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyTransferCompletedCommand(msg.PayoutRunId, msg.TutorId, msg.Period, msg.Amount, msg.Currency), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(TutorTransferCompleted), result.Errors);
        }
    }
}

internal sealed class TutorTransferCompletedConsumerDefinition : ConsumerDefinition<TutorTransferCompletedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<TutorTransferCompletedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and skips.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
