using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyCertificateReadyCommand(Guid CertificateId, Guid StudentId, string CourseTitle) : ICommand;
