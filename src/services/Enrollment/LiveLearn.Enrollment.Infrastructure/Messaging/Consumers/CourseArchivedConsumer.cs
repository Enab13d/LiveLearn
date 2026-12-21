using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Catalog;
using LiveLearn.Enrollment.Infrastructure.Contexts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Enrollment.Infrastructure.Messaging.Consumers;


// Catalog archives only a published course, so a missing row means CoursePublishedEvent hasn't been
// applied yet: retried until it is. Archived is terminal; a redelivery is a no-op.
internal sealed class CourseArchivedConsumer(WriteDbContext dbContext, IUnitOfWork unitOfWork) : IConsumer<CourseArchivedEvent>
{
    public async Task Consume(ConsumeContext<CourseArchivedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var course = await dbContext.CourseRevisions.FirstOrDefaultAsync(e => e.CourseId == msg.CourseId, ct)
            ?? throw new InvalidOperationException(
                $"Course {msg.CourseId} archive arrived before CoursePublishedEvent");

        if (course.IsArchived) return;

        course.IsArchived = true;

        await unitOfWork.CommitAsync(ct);
    }
}

internal sealed class CourseArchivedConsumerDefinition : ConsumerDefinition<CourseArchivedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CourseArchivedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // covers an archive waiting for CoursePublishedEvent, and a concurrent update of the same row
        // (a serialization failure under the outbox's RepeatableRead transaction)
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(10, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
