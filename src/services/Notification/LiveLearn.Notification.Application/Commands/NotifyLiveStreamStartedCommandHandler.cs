using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Commands;


// One notification per active student and session. All inserts share the consumer's outbox transaction; a
// redelivery or retry skips the students who already have theirs.
internal sealed class NotifyLiveStreamStartedCommandHandler(
    IUserNotificationRepository repository,
    ICourseEnrolleeReader enrollees,
    ICourseTitleLookup titles,
    TimeProvider timeProvider) : ICommandHandler<NotifyLiveStreamStartedCommand>
{
    public async Task<Result> Handle(NotifyLiveStreamStartedCommand request, CancellationToken ct)
    {
        const NotificationType type = NotificationType.LiveStreamStarted;

        var studentIds = await enrollees.GetActiveStudentIdsAsync(request.CourseId, ct);
        if (studentIds.Count == 0) return Result.Success();

        var courseTitle = await titles.GetTitleAsync(request.CourseId, ct);
        var body = courseTitle is null ? request.SessionTitle : $"{courseTitle}: {request.SessionTitle}";
        var actionUrl = $"/live/{request.CourseId}";
        var createdAt = timeProvider.GetUtcNow();

        // The host is the course owner, who is normally not enrolled; skipped in case they are.
        foreach (var studentId in studentIds.Where(id => id != request.HostId))
        {
            if (await repository.ExistsAsync(NotificationAudience.User, studentId, type, request.SessionId, ct)) continue;

            var notification = UserNotification.Create(
                studentId, type, request.SessionId, "Live session started", body, actionUrl, createdAt);
            await repository.AddAsync(notification, ct);
        }

        return Result.Success();
    }
}
