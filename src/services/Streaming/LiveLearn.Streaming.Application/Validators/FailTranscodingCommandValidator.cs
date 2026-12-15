using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class FailTranscodingCommandValidator : AbstractValidator<FailTranscodingCommand>
{
    public FailTranscodingCommandValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
    }
}
