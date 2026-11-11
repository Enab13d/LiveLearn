using FluentValidation;
using LiveLearn.Payment.Application.Commands;

namespace LiveLearn.Payment.Application.Validators;


// Shape only; the refund rules (paid, window, enrolled) are the aggregate's (D6).
public sealed class RequestLineRefundCommandValidator : AbstractValidator<RequestLineRefundCommand>
{
    public RequestLineRefundCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.OrderLineId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
