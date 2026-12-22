using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Application.Services;

namespace LiveLearn.Notification.Application.Commands;


// A bulk update instead of MarkRead per aggregate: the bell's "read all" may cover many notifications.
internal sealed class MarkAllNotificationsReadCommandHandler(
    ICurrentUser currentUser,
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<MarkAllNotificationsReadCommand>
{
    public async Task<Result> Handle(MarkAllNotificationsReadCommand request, CancellationToken ct)
    {
        await repository.MarkAllReadAsync(currentUser.UserId, currentUser.IsAdmin, timeProvider.GetUtcNow(), ct);

        return Result.Success();
    }
}
