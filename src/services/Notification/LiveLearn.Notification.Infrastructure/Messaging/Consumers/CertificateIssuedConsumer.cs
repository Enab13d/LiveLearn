using LiveLearn.Contracts.Certificate;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Tells the student their certificate can be downloaded.
internal sealed class CertificateIssuedConsumer(ISender mediator, ILogger<CertificateIssuedConsumer> logger)
    : IConsumer<CertificateIssuedEvent>
{
    public async Task Consume(ConsumeContext<CertificateIssuedEvent> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyCertificateReadyCommand(msg.CertificateId, msg.StudentId, msg.CourseTitle), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(CertificateIssuedEvent), result.Errors);
        }
    }
}

internal sealed class CertificateIssuedConsumerDefinition : ConsumerDefinition<CertificateIssuedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CertificateIssuedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and skips.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
