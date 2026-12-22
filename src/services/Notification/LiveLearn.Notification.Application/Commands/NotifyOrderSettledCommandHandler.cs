using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per order; a redelivery finds it and adds none.
internal sealed class NotifyOrderSettledCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyOrderSettledCommand>
{
    public async Task<Result> Handle(NotifyOrderSettledCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.OrderSettled;
        if (await repository.ExistsAsync(NotificationAudience.User, request.StudentId, type, request.OrderId, ct))
            return Result.Success();

        // OrderSettled doesn't say whether a line failed enrollment (and was refunded); the orders page shows that.
        var notification = UserNotification.Create(
            request.StudentId, type, request.OrderId, "Order complete",
            "Your order is complete. See the details in your orders.", "/orders", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
