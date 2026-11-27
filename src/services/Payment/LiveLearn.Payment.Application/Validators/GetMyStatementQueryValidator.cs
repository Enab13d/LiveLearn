using FluentValidation;
using LiveLearn.Payment.Application.Queries;

namespace LiveLearn.Payment.Application.Validators;


public sealed class GetMyStatementQueryValidator : AbstractValidator<GetMyStatementQuery>
{
    public GetMyStatementQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
