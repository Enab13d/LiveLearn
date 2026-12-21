using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Catalog;
using LiveLearn.Enrollment.Infrastructure.Contexts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Enrollment.Infrastructure.Messaging.Consumers;


// Catalog raises a price change only for a published course, so a missing row means CoursePublishedEvent
// hasn't been applied yet: retried until it is. A change whose PriceVersion
// isn't higher than the stored one is a no-op.
internal sealed class CoursePriceChangedConsumer(WriteDbContext dbContext, IUnitOfWork unitOfWork) : IConsumer<CoursePriceChangedEvent>
{
    public async Task Consume(ConsumeContext<CoursePriceChangedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var course = await dbContext.CourseRevisions.FirstOrDefaultAsync(e => e.CourseId == msg.CourseId, ct)
            ?? throw new InvalidOperationException(
                $"Course {msg.CourseId} price change arrived before CoursePublishedEvent");

        if (msg.PriceVersion <= course.PriceVersion) return;

        course.Price = msg.NewPrice;
        course.PriceVersion = msg.PriceVersion;

        await unitOfWork.CommitAsync(ct);
    }
}

internal sealed class CoursePriceChangedConsumerDefinition : ConsumerDefinition<CoursePriceChangedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CoursePriceChangedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // covers a change waiting for CoursePublishedEvent, and a concurrent update of the same row
        // (a serialization failure under the outbox's RepeatableRead transaction)
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(10, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
