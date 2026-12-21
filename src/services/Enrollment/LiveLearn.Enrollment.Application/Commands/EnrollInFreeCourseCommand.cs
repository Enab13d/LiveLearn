using LiveLearn.BuildingBlocks;

namespace LiveLearn.Enrollment.Application.Commands;

// Sent by the free-enrollment endpoint; the student is the caller (ICurrentUser). Bypasses Ordering and Payment.
public sealed record EnrollInFreeCourseCommand(Guid CourseId) : ICommand;
