using FluentValidation;
using LiveLearn.Identity.Application.Commands;

namespace LiveLearn.Identity.Application.Validators;

public sealed class SetAvatarCommandValidator : AbstractValidator<SetAvatarCommand>
{
    public SetAvatarCommandValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(256);
    }
}
