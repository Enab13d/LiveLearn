using LiveLearn.Contracts.Enrollment;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Projection only for now; US-NO01 point 6 adds the EnrollmentConfirmed notification here (one consumer per message).
internal sealed class EnrollmentActivatedConsumer(CourseEnrollmentProjection projection) : IConsumer<EnrollmentActivatedEvent>
{
    public Task Consume(ConsumeContext<EnrollmentActivatedEvent> context)
    {
        var msg = context.Message;

        return projection.ApplyAsync(msg.CourseId, msg.StudentId, CourseEnrollmentStatus.Active, msg.Version, context.CancellationToken);
    }
}

internal sealed class EnrollmentActivatedConsumerDefinition : ConsumerDefinition<EnrollmentActivatedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<EnrollmentActivatedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Transient Mongo errors are retried; the projection's guard makes a retry or redelivery a no-op.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
