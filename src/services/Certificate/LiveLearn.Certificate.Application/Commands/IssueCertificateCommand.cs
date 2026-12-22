using LiveLearn.BuildingBlocks;

namespace LiveLearn.Certificate.Application.Commands;


// Sent by the CourseCompletedEvent consumer; no caller to authorize.
public sealed record IssueCertificateCommand(Guid StudentId, Guid CourseId) : ICommand;
