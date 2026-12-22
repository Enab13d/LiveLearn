using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record MarkNotificationReadCommand(Guid NotificationId) : ICommand;
