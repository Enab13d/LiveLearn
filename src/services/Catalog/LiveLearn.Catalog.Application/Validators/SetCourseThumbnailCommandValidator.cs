using FluentValidation;
using LiveLearn.Catalog.Application.Commands;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class SetCourseThumbnailCommandValidator : AbstractValidator<SetCourseThumbnailCommand>
{
    public SetCourseThumbnailCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Key).NotEmpty().MaximumLength(256);
    }
}
