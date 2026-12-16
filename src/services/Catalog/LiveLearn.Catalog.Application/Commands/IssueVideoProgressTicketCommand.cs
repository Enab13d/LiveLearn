using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Commands;

public sealed record IssueVideoProgressTicketCommand(Guid CourseId, Guid LectureId) : ICommand<ProgressTicketDto>;
