using LiveLearn.BuildingBlocks;
using LiveLearn.Identity.Application.Dto;

namespace LiveLearn.Identity.Application.Commands;

public sealed record RequestAvatarUploadCommand(string ContentType) : ICommand<AvatarUploadUrlDto>;
