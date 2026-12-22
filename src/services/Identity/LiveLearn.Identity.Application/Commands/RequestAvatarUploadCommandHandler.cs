using LiveLearn.BuildingBlocks;
using LiveLearn.Identity.Application.Dto;
using LiveLearn.Identity.Application.Services;

namespace LiveLearn.Identity.Application.Commands;

// Only hands out an upload URL; the user changes when the upload is confirmed (SetAvatarCommand).
internal sealed class RequestAvatarUploadCommandHandler(ICurrentUser currentUser, IAvatarStorage avatarStorage)
    : ICommandHandler<RequestAvatarUploadCommand, AvatarUploadUrlDto>
{
    public async Task<Result<AvatarUploadUrlDto>> Handle(RequestAvatarUploadCommand request, CancellationToken ct)
    {
        var key = UserAvatar.NewUploadKey(currentUser.UserId, request.ContentType);
        var uploadUrl = await avatarStorage.GetUploadUrlAsync(key, request.ContentType, ct);

        return Result<AvatarUploadUrlDto>.Success(new AvatarUploadUrlDto(key, uploadUrl));
    }
}
