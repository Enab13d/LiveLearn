using FluentValidation;
using LiveLearn.Streaming.Application.Queries;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class GetActiveLiveSessionQueryValidator : AbstractValidator<GetActiveLiveSessionQuery>
{
    public GetActiveLiveSessionQueryValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.WatchTicket).NotEmpty();
    }
}
