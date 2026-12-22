using LiveLearn.BuildingBlocks;
using LiveLearn.Identity.Application.Dto;
using LiveLearn.Identity.Application.Repositories;
using LiveLearn.Identity.Application.Services;
using LiveLearn.Identity.Domain.Errors;

namespace LiveLearn.Identity.Application.Commands;

internal sealed class SetAvatarCommandHandler(
    ICurrentUser currentUser,
    IUserRepository userRepository,
    IAvatarStorage avatarStorage,
    IUnitOfWork unitOfWork) : ICommandHandler<SetAvatarCommand, UserProfileDto>
{
    public async Task<Result<UserProfileDto>> Handle(SetAvatarCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, ct);
        if (user is null) return Result<UserProfileDto>.Failure(UserErrors.NotFound);

        if (!UserAvatar.IsUploadKeyOf(user.Id, request.Key))
            return Result<UserProfileDto>.Failure(UserErrors.AvatarNotUploaded);

        // A presigned PUT can't cap the size: check what arrived before it becomes public. The type is
        // the one the upload URL was signed for.
        var upload = await avatarStorage.GetUploadInfoAsync(request.Key, ct);
        if (upload is null) return Result<UserProfileDto>.Failure(UserErrors.AvatarNotUploaded);

        if (upload.SizeBytes > UserAvatar.MaxSizeBytes || !UserAvatar.Extensions.ContainsKey(upload.ContentType))
            return Result<UserProfileDto>.Failure(UserErrors.AvatarInvalid);

        var publicKey = UserAvatar.PublicKeyFor(request.Key);
        await avatarStorage.PublishAsync(request.Key, publicKey, ct);

        user.SetAvatar(avatarStorage.GetPublicUrl(publicKey));
        await unitOfWork.CommitAsync(ct);

        return Result<UserProfileDto>.Success(new UserProfileDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.AvatarUrl,
            user.Bio));
    }
}
