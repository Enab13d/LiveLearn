using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Dto;

// UnreadCount covers all of the caller's notifications, not only this page (the bell's badge).
public sealed record UserNotificationsDto(PagedResult<UserNotificationDto> Notifications, long UnreadCount);
