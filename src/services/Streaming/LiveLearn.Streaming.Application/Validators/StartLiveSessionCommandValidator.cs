using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class StartLiveSessionCommandValidator : AbstractValidator<StartLiveSessionCommand>
{
    public StartLiveSessionCommandValidator()
    {
        RuleFor(x => x.HostTicket).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}
