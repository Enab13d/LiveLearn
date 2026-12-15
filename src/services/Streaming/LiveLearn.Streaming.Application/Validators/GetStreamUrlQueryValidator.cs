using FluentValidation;
using LiveLearn.Streaming.Application.Queries;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class GetStreamUrlQueryValidator : AbstractValidator<GetStreamUrlQuery>
{
    public GetStreamUrlQueryValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.WatchTicket).NotEmpty();
    }
}
