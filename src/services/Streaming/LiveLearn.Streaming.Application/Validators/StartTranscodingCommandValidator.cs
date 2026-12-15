using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class StartTranscodingCommandValidator : AbstractValidator<StartTranscodingCommand>
{
    public StartTranscodingCommandValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.LectureId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.RawObjectKey).NotEmpty();
    }
}
