using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class JoinLiveSessionCommandValidator : AbstractValidator<JoinLiveSessionCommand>
{
    public JoinLiveSessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.WatchTicket).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}
