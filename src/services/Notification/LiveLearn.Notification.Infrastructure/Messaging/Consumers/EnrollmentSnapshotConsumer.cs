using LiveLearn.Contracts.Enrollment;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Backfill from Enrollment's RepublishEnrollmentSnapshotsCommand, through the same version guard.
internal sealed class EnrollmentSnapshotConsumer(CourseEnrollmentProjection projection) : IConsumer<EnrollmentSnapshotEvent>
{
    public Task Consume(ConsumeContext<EnrollmentSnapshotEvent> context)
    {
        var msg = context.Message;

        return projection.ApplyAsync(msg.CourseId, msg.StudentId, ToStatus(msg.Status), msg.Version, context.CancellationToken);
    }

    // Enrollment sends its status name: only Revoked loses access, Active and Completed keep it.
    private static CourseEnrollmentStatus ToStatus(string status) =>
        status == "Revoked" ? CourseEnrollmentStatus.Revoked : CourseEnrollmentStatus.Active;
}

internal sealed class EnrollmentSnapshotConsumerDefinition : ConsumerDefinition<EnrollmentSnapshotConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<EnrollmentSnapshotConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Transient Mongo errors are retried; the projection's guard makes a retry or redelivery a no-op.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
