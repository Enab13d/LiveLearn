using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyLiveStreamStartedCommand(Guid SessionId, Guid CourseId, Guid HostId, string SessionTitle) : ICommand;
