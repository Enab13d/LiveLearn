using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Errors;

namespace LiveLearn.Catalog.Application.Commands;

// Only hands out an upload URL; the course changes when the owner confirms the upload (SetCourseThumbnailCommand).
internal sealed class RequestCourseThumbnailUploadCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IStorageService storageService) : ICommandHandler<RequestCourseThumbnailUploadCommand, ThumbnailUploadUrlDto>
{
    public async Task<Result<ThumbnailUploadUrlDto>> Handle(RequestCourseThumbnailUploadCommand request, CancellationToken ct)
    {
        var course = await courseRepository.GetByIdAsync(request.CourseId, ct);
        if (course is null) return Result<ThumbnailUploadUrlDto>.Failure(CourseErrors.NotFound);

        if (course.TutorId != currentUser.UserId) return Result<ThumbnailUploadUrlDto>.Failure(CourseErrors.Forbidden);

        var editable = course.EnsureEditable();
        if (!editable.IsSuccess) return Result<ThumbnailUploadUrlDto>.Failure(editable.FirstError);

        var key = CourseThumbnail.NewUploadKey(request.CourseId, request.ContentType);
        var uploadUrl = await storageService.GetThumbnailUploadUrlAsync(key, request.ContentType, ct);

        return Result<ThumbnailUploadUrlDto>.Success(new ThumbnailUploadUrlDto(key, uploadUrl));
    }
}
