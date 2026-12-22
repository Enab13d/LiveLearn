using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per order; a redelivery finds it and adds none.
internal sealed class NotifyOrderCancelledCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyOrderCancelledCommand>
{
    public async Task<Result> Handle(NotifyOrderCancelledCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.OrderCancelled;
        if (await repository.ExistsAsync(NotificationAudience.User, request.StudentId, type, request.OrderId, ct))
            return Result.Success();

        // A payment that arrives after the cancel is refunded by the saga (LatePayment); the reason is an internal code, not shown.
        var notification = UserNotification.Create(
            request.StudentId, type, request.OrderId, "Order cancelled",
            "Your order was cancelled. If a payment went through, it will be refunded.", "/orders", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
