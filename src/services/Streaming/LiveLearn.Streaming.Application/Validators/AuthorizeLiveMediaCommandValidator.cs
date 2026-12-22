using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class AuthorizeLiveMediaCommandValidator : AbstractValidator<AuthorizeLiveMediaCommand>
{
    public AuthorizeLiveMediaCommandValidator()
    {
        RuleFor(x => x.Action).NotEmpty();
        RuleFor(x => x.Protocol).NotEmpty();
        RuleFor(x => x.Path).NotEmpty();
    }
}
