using LiveLearn.BuildingBlocks;
using LiveLearn.Identity.Application.Dto;

namespace LiveLearn.Identity.Application.Commands;

public sealed record SetAvatarCommand(string Key) : ICommand<UserProfileDto>;
