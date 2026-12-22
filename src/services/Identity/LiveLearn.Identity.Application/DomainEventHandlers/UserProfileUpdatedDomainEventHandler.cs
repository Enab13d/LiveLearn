using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Identity;
using LiveLearn.Identity.Domain.DomainEvents;

namespace LiveLearn.Identity.Application.DomainEventHandlers;


// Shares the edited profile name with other services; staged in the outbox and saved with the user.
internal sealed class UserProfileUpdatedDomainEventHandler(IEventBus eventBus, TimeProvider timeProvider) : IDomainEventHandler<UserProfileUpdatedDomainEvent>
{
    public async Task Handle(UserProfileUpdatedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(
            new UserProfileChangedEvent(
                notification.Id, notification.FirstName, notification.LastName, notification.DisplayName, timeProvider.GetUtcNow()),
            ct);
    }
}
