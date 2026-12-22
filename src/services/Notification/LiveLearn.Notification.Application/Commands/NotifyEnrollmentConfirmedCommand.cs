using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyEnrollmentConfirmedCommand(Guid EnrollmentId, Guid StudentId, Guid CourseId) : ICommand;
