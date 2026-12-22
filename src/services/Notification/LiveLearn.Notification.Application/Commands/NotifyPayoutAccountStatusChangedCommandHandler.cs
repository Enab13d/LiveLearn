using System.Security.Cryptography;
using System.Text;
using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per status change. The event has no id of its own, so the source id is a hash of
// (TutorId, Status, OccurredOn): a redelivery maps to the same notification, a later change to a new one.
internal sealed class NotifyPayoutAccountStatusChangedCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyPayoutAccountStatusChangedCommand>
{
    public async Task<Result> Handle(NotifyPayoutAccountStatusChangedCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.PayoutAccountStatusChanged;
        var sourceId = SourceIdOf(request);
        if (await repository.ExistsAsync(NotificationAudience.User, request.TutorId, type, sourceId, ct))
            return Result.Success();

        // Payment sends PendingVerification, Ready or Restricted; anything else gets the generic text.
        var (title, body) = request.Status switch
        {
            "PendingVerification" => ("Payout account under review", "Stripe is verifying your payout account."),
            "Ready" => ("Payout account ready", "Your payout account is active: your earnings are paid out every month."),
            "Restricted" => ("Action required: payout account",
                "Stripe needs more information before it can pay you. Open your payout account to fix it."),
            _ => ("Payout account updated", "Your payout account status changed.")
        };

        // The payout card lives on the author dashboard.
        var notification = UserNotification.Create(
            request.TutorId, type, sourceId, title, body, "/author/dashboard", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }

    private static Guid SourceIdOf(NotifyPayoutAccountStatusChangedCommand request)
        => new(MD5.HashData(Encoding.UTF8.GetBytes($"{request.TutorId:N}|{request.Status}|{request.OccurredOn.UtcTicks}")));
}
