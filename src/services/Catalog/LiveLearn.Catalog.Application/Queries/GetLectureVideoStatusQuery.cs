using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Queries;


public sealed record GetLectureVideoStatusQuery(Guid CourseId, Guid LectureId) : IQuery<LectureVideoStatusDto>;
