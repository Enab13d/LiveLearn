using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per certificate; a redelivery finds it and adds none.
internal sealed class NotifyCertificateReadyCommandHandler(
    IUserNotificationRepository repository,
    TimeProvider timeProvider) : ICommandHandler<NotifyCertificateReadyCommand>
{
    public async Task<Result> Handle(NotifyCertificateReadyCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.CertificateReady;
        if (await repository.ExistsAsync(NotificationAudience.User, request.StudentId, type, request.CertificateId, ct))
            return Result.Success();

        var notification = UserNotification.Create(
            request.StudentId, type, request.CertificateId, "Certificate ready",
            $"Your certificate for {request.CourseTitle} is ready to download.", "/certificates", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
