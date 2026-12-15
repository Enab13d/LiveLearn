using LiveLearn.Streaming.Application.Commands;
using LiveLearn.Streaming.Application.Messages;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// The video is committed; queues its transcoding on this instance.
internal sealed class TranscodeVideoConsumer(ISender mediator, ILogger<TranscodeVideoConsumer> logger)
    : IConsumer<TranscodeVideo>
{
    public async Task Consume(ConsumeContext<TranscodeVideo> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(TranscodeVideo), msg);

        var result = await mediator.Send(new QueueTranscodingCommand(msg.VideoId), context.CancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Successfully processed message {messageName}",
                nameof(TranscodeVideo));
        }
        else
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(TranscodeVideo), result.Errors);
        }
    }
}

internal sealed class TranscodeVideoConsumerDefinition : ConsumerDefinition<TranscodeVideoConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<TranscodeVideoConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
