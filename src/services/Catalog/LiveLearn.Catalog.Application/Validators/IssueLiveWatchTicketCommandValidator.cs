using FluentValidation;
using LiveLearn.Catalog.Application.Commands;

namespace LiveLearn.Catalog.Application.Validators;

public sealed class IssueLiveWatchTicketCommandValidator : AbstractValidator<IssueLiveWatchTicketCommand>
{
    public IssueLiveWatchTicketCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
    }
}
