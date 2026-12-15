using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class CompleteTranscodingCommandValidator : AbstractValidator<CompleteTranscodingCommand>
{
    public CompleteTranscodingCommandValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.HlsKeyPrefix).NotEmpty();
        RuleFor(x => x.Duration).GreaterThan(TimeSpan.Zero);
        RuleFor(x => x.FileSizeBytes).GreaterThan(0);
    }
}
