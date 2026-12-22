using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Catalog;
using LiveLearn.Certificate.Infrastructure.Contexts;
using LiveLearn.Certificate.Infrastructure.Models;
using MassTransit;

namespace LiveLearn.Certificate.Infrastructure.Messaging.Consumers;


// Upserts the course title only if newer than the stored one (a republish carries the current title).
internal sealed class CoursePublishedConsumer(WriteDbContext dbContext, IUnitOfWork unitOfWork) : IConsumer<CoursePublishedEvent>
{
    public async Task Consume(ConsumeContext<CoursePublishedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var projection = await dbContext.CourseProjections.FindAsync([msg.CourseId], ct);
        if (projection is null)
            dbContext.CourseProjections.Add(CourseProjection.Create(msg.CourseId, msg.Title, msg.PublishedAt));
        else
            projection.ApplyTitle(msg.Title, msg.PublishedAt);

        await unitOfWork.CommitAsync(ct);
    }
}

internal sealed class CoursePublishedConsumerDefinition : ConsumerDefinition<CoursePublishedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CoursePublishedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // a concurrent insert of the same key or an xmin conflict is retried against fresh state
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
