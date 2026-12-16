using FluentValidation;
using LiveLearn.Catalog.Application.Queries;

namespace LiveLearn.Catalog.Application.Validators;


public sealed class GetCourseTitlesQueryValidator : AbstractValidator<GetCourseTitlesQuery>
{
    public GetCourseTitlesQueryValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().Must(ids => ids.Count <= 50).WithMessage("At most 50 course ids are allowed.");
    }
}
