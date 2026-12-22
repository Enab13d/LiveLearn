using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Dto;

public sealed record UserNotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    string? ActionUrl,
    bool IsRead,
    DateTimeOffset CreatedAt);
