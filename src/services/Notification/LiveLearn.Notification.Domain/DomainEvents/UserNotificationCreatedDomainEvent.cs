using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Domain.DomainEvents;

public sealed record UserNotificationCreatedDomainEvent(
    Guid NotificationId,
    NotificationAudience Audience,
    Guid? RecipientId,
    NotificationType Type,
    string Title,
    string Body,
    string? ActionUrl,
    DateTimeOffset CreatedAt) : IDomainEvent;
