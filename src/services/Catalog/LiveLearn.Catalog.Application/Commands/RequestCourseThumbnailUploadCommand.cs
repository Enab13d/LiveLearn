using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Commands;

public sealed record RequestCourseThumbnailUploadCommand(Guid CourseId, string ContentType) : ICommand<ThumbnailUploadUrlDto>;
