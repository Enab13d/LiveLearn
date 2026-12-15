using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Commands;

// Sent after the owner has uploaded the image to the key from RequestCourseThumbnailUploadCommand.
public sealed record SetCourseThumbnailCommand(Guid CourseId, string Key) : ICommand<CourseDto>;
