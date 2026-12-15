using LiveLearn.Contracts.Catalog;
using LiveLearn.Streaming.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// Catalog marked the raw upload complete; creates the video and queues its transcoding.
internal sealed class LectureVideoUploadedConsumer(ISender mediator, ILogger<LectureVideoUploadedConsumer> logger)
    : IConsumer<LectureVideoUploadedEvent>
{
    public async Task Consume(ConsumeContext<LectureVideoUploadedEvent> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(LectureVideoUploadedEvent), msg);

        var result = await mediator.Send(
            new StartTranscodingCommand(msg.VideoId, msg.LectureId, msg.CourseId, msg.ObjectKey),
            context.CancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Successfully processed message {messageName}",
                nameof(LectureVideoUploadedEvent));
        }
        else
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(LectureVideoUploadedEvent), result.Errors);
        }
    }
}

internal sealed class LectureVideoUploadedConsumerDefinition : ConsumerDefinition<LectureVideoUploadedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<LectureVideoUploadedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the _id key; the retry finds the video and changes nothing.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
