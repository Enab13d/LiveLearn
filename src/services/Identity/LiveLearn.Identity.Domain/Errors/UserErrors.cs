using LiveLearn.BuildingBlocks;

namespace LiveLearn.Identity.Domain.Errors;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("User.NotFound", "User was not found.");
    public static readonly Error AvatarNotUploaded = Error.Validation("User.AvatarNotUploaded", "No avatar was uploaded for this user under the given key.");
    public static readonly Error AvatarInvalid = Error.Validation("User.AvatarInvalid", "The avatar must be a JPEG, PNG or WebP image of at most 2 MB.");
    public static readonly Error EmailAlreadyTaken = Error.Conflict("User.EmailAlreadyTaken", "This email is already in  use.");
}
