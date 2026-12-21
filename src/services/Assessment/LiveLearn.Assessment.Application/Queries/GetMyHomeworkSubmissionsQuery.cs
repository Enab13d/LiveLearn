using LiveLearn.Assessment.Application.Dto;
using LiveLearn.BuildingBlocks;

namespace LiveLearn.Assessment.Application.Queries;


public sealed record GetMyHomeworkSubmissionsQuery(Guid HomeworkId, Guid CourseId) : IQuery<IReadOnlyList<MyHomeworkSubmissionDto>>;
