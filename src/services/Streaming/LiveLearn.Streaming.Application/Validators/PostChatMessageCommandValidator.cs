using FluentValidation;
using LiveLearn.Streaming.Application.Commands;

namespace LiveLearn.Streaming.Application.Validators;


// Content's length is the aggregate's rule (LiveSession.PostMessage).
public sealed class PostChatMessageCommandValidator : AbstractValidator<PostChatMessageCommand>
{
    public PostChatMessageCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.SenderId).NotEmpty();
        RuleFor(x => x.SenderName).NotEmpty();
        RuleFor(x => x.Content).NotNull();
    }
}
