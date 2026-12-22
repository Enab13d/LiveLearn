using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Entities;

namespace LiveLearn.Catalog.Application.Commands;

internal sealed class CreateCourseCommandHandler(ICurrentUser currentUser, ICourseRepository courseRepository, IUnitOfWork unitOfWork) : ICommandHandler<CreateCourseCommand, CourseDto>
{
    public async Task<Result<CourseDto>> Handle(CreateCourseCommand request, CancellationToken ct)
    {
        // the category's existence is checked by CreateCourseCommandValidator
        var course = Course.Create(Guid.NewGuid(), currentUser.UserId, request.CategoryId, request.Title, request.Description, request.Price);
        await courseRepository.AddAsync(course, ct);
        await unitOfWork.CommitAsync(ct);
        CourseDto dto = new(course.Id, course.TutorId, course.CategoryId, course.Title, course.Description, course.ThumbnailUrl, course.Price, course.Status.ToString());
        return dto;
    }

}
