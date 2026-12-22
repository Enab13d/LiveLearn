using LiveLearn.Contracts.Catalog;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// The title the course was published with.
internal sealed class CoursePublishedConsumer(CourseTitleProjection projection) : IConsumer<CoursePublishedEvent>
{
    public Task Consume(ConsumeContext<CoursePublishedEvent> context)
    {
        var msg = context.Message;

        return projection.ApplyAsync(msg.CourseId, msg.Title, msg.PublishedAt, context.CancellationToken);
    }
}

internal sealed class CoursePublishedConsumerDefinition : ConsumerDefinition<CoursePublishedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CoursePublishedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Transient Mongo errors are retried; the projection's guard makes a retry or redelivery a no-op.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
