using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class QueueTranscodingCommandValidator : AbstractValidator<QueueTranscodingCommand>
{
    public QueueTranscodingCommandValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
    }
}
