using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class JoinVideoProgressCommandValidator : AbstractValidator<JoinVideoProgressCommand>
{
    public JoinVideoProgressCommandValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.Ticket).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}
