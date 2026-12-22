using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Errors;

namespace LiveLearn.Catalog.Application.Commands;

internal sealed class SetCourseThumbnailCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IStorageService storageService,
    IUnitOfWork unitOfWork) : ICommandHandler<SetCourseThumbnailCommand, CourseDto>
{
    public async Task<Result<CourseDto>> Handle(SetCourseThumbnailCommand request, CancellationToken ct)
    {
        var course = await courseRepository.GetByIdAsync(request.CourseId, ct);
        if (course is null) return Result<CourseDto>.Failure(CourseErrors.NotFound);

        if (course.TutorId != currentUser.UserId) return Result<CourseDto>.Failure(CourseErrors.Forbidden);

        // before the file is published: an archived course keeps its thumbnail
        var editable = course.EnsureEditable();
        if (!editable.IsSuccess) return Result<CourseDto>.Failure(editable.FirstError);

        if (!CourseThumbnail.IsUploadKeyOf(request.CourseId, request.Key))
            return Result<CourseDto>.Failure(CourseErrors.ThumbnailNotUploaded);

        // A presigned PUT can't cap the size: check what arrived before it becomes public.
        var upload = await storageService.GetThumbnailUploadInfoAsync(request.Key, ct);
        if (upload is null) return Result<CourseDto>.Failure(CourseErrors.ThumbnailNotUploaded);

        if (upload.SizeBytes > CourseThumbnail.MaxSizeBytes || !CourseThumbnail.Extensions.ContainsKey(upload.ContentType))
            return Result<CourseDto>.Failure(CourseErrors.ThumbnailInvalid);

        var publicKey = CourseThumbnail.PublicKeyFor(request.Key);
        await storageService.PublishThumbnailAsync(request.Key, publicKey, ct);

        var set = course.SetThumbnail(storageService.GetThumbnailPublicUrl(publicKey));
        if (!set.IsSuccess) return Result<CourseDto>.Failure(set.FirstError);

        await unitOfWork.CommitAsync(ct);

        return new CourseDto(
            Id: course.Id,
            TutorId: course.TutorId,
            CategoryId: course.CategoryId,
            Title: course.Title,
            Description: course.Description,
            ThumbnailUrl: course.ThumbnailUrl,
            Price: course.Price,
            Status: course.Status.ToString()
        );
    }
}
