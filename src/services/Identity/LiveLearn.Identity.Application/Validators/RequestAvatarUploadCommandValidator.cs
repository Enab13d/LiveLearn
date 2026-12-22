using FluentValidation;
using LiveLearn.Identity.Application.Commands;
using LiveLearn.Identity.Application.Services;

namespace LiveLearn.Identity.Application.Validators;

public sealed class RequestAvatarUploadCommandValidator : AbstractValidator<RequestAvatarUploadCommand>
{
    public RequestAvatarUploadCommandValidator()
    {
        RuleFor(x => x.ContentType)
            .Must(type => type is not null && UserAvatar.Extensions.ContainsKey(type))
            .WithMessage($"Content type must be one of: {string.Join(", ", UserAvatar.Extensions.Keys)}");
    }
}
