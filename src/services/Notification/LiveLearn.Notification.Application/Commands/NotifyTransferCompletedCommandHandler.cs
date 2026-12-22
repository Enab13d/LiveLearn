using System.Globalization;
using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per tutor and payout run; a redelivery finds it and adds none.
internal sealed class NotifyTransferCompletedCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyTransferCompletedCommand>
{
    public async Task<Result> Handle(NotifyTransferCompletedCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.TransferCompleted;
        if (await repository.ExistsAsync(NotificationAudience.User, request.TutorId, type, request.PayoutRunId, ct))
            return Result.Success();

        var body = string.Create(CultureInfo.InvariantCulture,
            $"Your earnings for {PayoutPeriod.ToMonthName(request.Period)} ({request.Amount:0.00} {request.Currency.ToUpperInvariant()}) were sent to your Stripe account.");
        var notification = UserNotification.Create(
            request.TutorId, type, request.PayoutRunId, "Earnings sent", body, "/author/dashboard", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
