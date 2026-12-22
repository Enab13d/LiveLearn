using FluentValidation;
using LiveLearn.Catalog.Application.Commands;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class IssueLiveHostTicketCommandValidator : AbstractValidator<IssueLiveHostTicketCommand>
{
    public IssueLiveHostTicketCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
    }
}
