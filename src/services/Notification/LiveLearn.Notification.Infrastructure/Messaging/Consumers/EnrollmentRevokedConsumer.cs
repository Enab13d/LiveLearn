using LiveLearn.Contracts.Enrollment;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// The student stops getting course-wide notifications such as live sessions.
internal sealed class EnrollmentRevokedConsumer(CourseEnrollmentProjection projection) : IConsumer<EnrollmentRevokedEvent>
{
    public Task Consume(ConsumeContext<EnrollmentRevokedEvent> context)
    {
        var msg = context.Message;

        return projection.ApplyAsync(msg.CourseId, msg.StudentId, CourseEnrollmentStatus.Revoked, msg.Version, context.CancellationToken);
    }
}

internal sealed class EnrollmentRevokedConsumerDefinition : ConsumerDefinition<EnrollmentRevokedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<EnrollmentRevokedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Transient Mongo errors are retried; the projection's guard makes a retry or redelivery a no-op.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
