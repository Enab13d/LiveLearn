using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per enrollment: a redelivery, or a reactivation of the same enrollment, finds it and adds none.
internal sealed class NotifyEnrollmentConfirmedCommandHandler(
    IUserNotificationRepository repository,
    ICourseTitleLookup titles,
    TimeProvider timeProvider) : ICommandHandler<NotifyEnrollmentConfirmedCommand>
{
    public async Task<Result> Handle(NotifyEnrollmentConfirmedCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.EnrollmentConfirmed;
        if (await repository.ExistsAsync(NotificationAudience.User, request.StudentId, type, request.EnrollmentId, ct))
            return Result.Success();

        var title = await titles.GetTitleAsync(request.CourseId, ct);
        var body = title is null ? "You're enrolled in a new course." : $"You're enrolled in {title}.";

        var notification = UserNotification.Create(
            request.StudentId, type, request.EnrollmentId, "Enrollment confirmed", body,
            $"/learn/{request.CourseId}", timeProvider.GetUtcNow());
        await repository.AddAsync(notification, ct);

        return Result.Success();
    }
}
