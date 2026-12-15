using FluentValidation;
using LiveLearn.Catalog.Application.Commands;
using LiveLearn.Catalog.Application.Services;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class RequestCourseThumbnailUploadCommandValidator : AbstractValidator<RequestCourseThumbnailUploadCommand>
{
    public RequestCourseThumbnailUploadCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.ContentType)
            .Must(type => type is not null && CourseThumbnail.Extensions.ContainsKey(type))
            .WithMessage($"Content type must be one of: {string.Join(", ", CourseThumbnail.Extensions.Keys)}");
    }
}
