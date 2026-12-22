using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class EndLiveSessionCommandValidator : AbstractValidator<EndLiveSessionCommand>
{
    public EndLiveSessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
    }
}
