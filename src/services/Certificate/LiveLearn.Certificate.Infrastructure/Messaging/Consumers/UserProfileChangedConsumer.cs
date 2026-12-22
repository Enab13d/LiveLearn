using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Identity;
using LiveLearn.Certificate.Infrastructure.Contexts;
using LiveLearn.Certificate.Infrastructure.Models;
using MassTransit;

namespace LiveLearn.Certificate.Infrastructure.Messaging.Consumers;


// Upserts the user's first / last name only if newer than the stored one.
internal sealed class UserProfileChangedConsumer(WriteDbContext dbContext, IUnitOfWork unitOfWork) : IConsumer<UserProfileChangedEvent>
{
    public async Task Consume(ConsumeContext<UserProfileChangedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var projection = await dbContext.UserProjections.FindAsync([msg.UserId], ct);
        if (projection is null)
            dbContext.UserProjections.Add(UserProjection.Create(msg.UserId, msg.FirstName, msg.LastName, msg.OccurredOn));
        else
            projection.ApplyName(msg.FirstName, msg.LastName, msg.OccurredOn);

        await unitOfWork.CommitAsync(ct);
    }
}

internal sealed class UserProfileChangedConsumerDefinition : ConsumerDefinition<UserProfileChangedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<UserProfileChangedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // a concurrent insert of the same key or an xmin conflict is retried against fresh state
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
