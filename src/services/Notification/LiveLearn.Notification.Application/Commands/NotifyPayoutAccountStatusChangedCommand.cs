using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyPayoutAccountStatusChangedCommand(Guid TutorId, string Status, DateTimeOffset OccurredOn) : ICommand;
