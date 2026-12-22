using LiveLearn.Contracts.Catalog;
using LiveLearn.Notification.Infrastructure.Projections;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// May arrive before CoursePublishedEvent; the time guard keeps whichever is newer.
internal sealed class CourseTitleChangedConsumer(CourseTitleProjection projection) : IConsumer<CourseTitleChangedEvent>
{
    public Task Consume(ConsumeContext<CourseTitleChangedEvent> context)
    {
        var msg = context.Message;

        return projection.ApplyAsync(msg.CourseId, msg.Title, msg.OccurredOn, context.CancellationToken);
    }
}

internal sealed class CourseTitleChangedConsumerDefinition : ConsumerDefinition<CourseTitleChangedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CourseTitleChangedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Transient Mongo errors are retried; the projection's guard makes a retry or redelivery a no-op.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
