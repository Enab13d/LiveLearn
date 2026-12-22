using FluentValidation;
using LiveLearn.Catalog.Application.Commands;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class AddLectureCommandValidator : AbstractValidator<AddLectureCommand>
{
    public AddLectureCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(128);
        RuleFor(x => x.LectureType).IsInEnum();
        RuleFor(x => x.Description).NotEmpty();
    }
}
