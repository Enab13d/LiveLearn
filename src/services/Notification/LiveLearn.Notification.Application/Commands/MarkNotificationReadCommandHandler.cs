using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Errors;

namespace LiveLearn.Notification.Application.Commands;


// Another user's notification answers NotFound. Marking a read one again succeeds without a write.
internal sealed class MarkNotificationReadCommandHandler(
    ICurrentUser currentUser,
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<MarkNotificationReadCommand>
{
    public async Task<Result> Handle(MarkNotificationReadCommand request, CancellationToken ct)
    {
        var notification = await repository.GetVisibleAsync(request.NotificationId, currentUser.UserId, currentUser.IsAdmin, ct);
        if (notification is null) return Result.Failure(UserNotificationErrors.NotFound);

        if (notification.IsRead) return Result.Success();

        notification.MarkRead(timeProvider.GetUtcNow());
        await repository.UpdateReadStateAsync(notification, ct);

        return Result.Success();
    }
}
