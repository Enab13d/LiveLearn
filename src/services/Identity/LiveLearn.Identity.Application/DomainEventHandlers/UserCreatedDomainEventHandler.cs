using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Identity;
using LiveLearn.Identity.Domain.DomainEvents;

namespace LiveLearn.Identity.Application.DomainEventHandlers;


// Shares the new user's name with other services; staged in the outbox and saved with the user.
internal sealed class UserCreatedDomainEventHandler(IEventBus eventBus, TimeProvider timeProvider) : IDomainEventHandler<UserCreatedDomainEvent>
{
    public async Task Handle(UserCreatedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(
            new UserProfileChangedEvent(
                notification.Id, notification.FirstName, notification.LastName, notification.DisplayName, timeProvider.GetUtcNow()),
            ct);
    }
}
