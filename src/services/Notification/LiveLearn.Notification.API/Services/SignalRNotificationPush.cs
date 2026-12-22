using LiveLearn.Notification.API.Hubs;
using LiveLearn.Notification.Application.Dto;
using LiveLearn.Notification.Application.Services;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Notification.API.Services;


internal sealed class SignalRNotificationPush(IHubContext<NotificationHub> hubContext) : INotificationPush
{
    private const string NotificationReceived = "NotificationReceived";

    public Task ToUserAsync(Guid userId, UserNotificationDto notification, CancellationToken ct) =>
        hubContext.Clients.Group(NotificationHub.UserGroup(userId)).SendAsync(NotificationReceived, notification, ct);

    public Task ToAdminsAsync(UserNotificationDto notification, CancellationToken ct) =>
        hubContext.Clients.Group(NotificationHub.AdminsGroup).SendAsync(NotificationReceived, notification, ct);
}
