using LiveLearn.Contracts.Enrollment;
using LiveLearn.Notification.Application.Commands;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Updates the enrollee projection, then notifies the student (one consumer per message type).
internal sealed class EnrollmentActivatedConsumer(
    CourseEnrollmentProjection projection,
    ISender mediator,
    ILogger<EnrollmentActivatedConsumer> logger) : IConsumer<EnrollmentActivatedEvent>
{
    public async Task Consume(ConsumeContext<EnrollmentActivatedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        await projection.ApplyAsync(msg.CourseId, msg.StudentId, CourseEnrollmentStatus.Active, msg.Version, ct);

        var result = await mediator.Send(new NotifyEnrollmentConfirmedCommand(msg.EnrollmentId, msg.StudentId, msg.CourseId), ct);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(EnrollmentActivatedEvent), result.Errors);
        }
    }
}

internal sealed class EnrollmentActivatedConsumerDefinition : ConsumerDefinition<EnrollmentActivatedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<EnrollmentActivatedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and adds nothing.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
