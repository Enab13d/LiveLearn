using System.Globalization;
using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per payout run, stored once for all admins; a redelivery finds it and adds none.
internal sealed class NotifyPayoutRunAbortedCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyPayoutRunAbortedCommand>
{
    public async Task<Result> Handle(NotifyPayoutRunAbortedCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.PayoutRunAborted;
        if (await repository.ExistsAsync(NotificationAudience.Admins, null, type, request.PayoutRunId, ct))
            return Result.Success();

        var currency = request.Currency.ToUpperInvariant();
        var body = string.Create(CultureInfo.InvariantCulture,
            $"The {PayoutPeriod.ToMonthName(request.Period)} payout run needed {request.Required:0.00} {currency}, " +
            $"but only {request.Available:0.00} {currency} was available. Nothing was sent; the earnings roll over to the next run.");
        var notification = UserNotification.CreateForAdmins(
            type, request.PayoutRunId, "Payout run aborted", body, timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
