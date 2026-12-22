using LiveLearn.Contracts.Streaming;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Notifies every active enrollee of the course, from the local projection (no call to Enrollment).
internal sealed class LiveStreamStartedConsumer(ISender mediator, ILogger<LiveStreamStartedConsumer> logger)
    : IConsumer<LiveStreamStartedEvent>
{
    public async Task Consume(ConsumeContext<LiveStreamStartedEvent> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyLiveStreamStartedCommand(msg.SessionId, msg.CourseId, msg.HostId, msg.Title), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(LiveStreamStartedEvent), result.Errors);
        }
    }
}

internal sealed class LiveStreamStartedConsumerDefinition : ConsumerDefinition<LiveStreamStartedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<LiveStreamStartedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry skips the students already notified.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
