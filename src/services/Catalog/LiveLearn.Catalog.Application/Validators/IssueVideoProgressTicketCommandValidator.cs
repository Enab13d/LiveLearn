using FluentValidation;
using LiveLearn.Catalog.Application.Commands;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class IssueVideoProgressTicketCommandValidator : AbstractValidator<IssueVideoProgressTicketCommand>
{
    public IssueVideoProgressTicketCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.LectureId).NotEmpty();
    }
}
