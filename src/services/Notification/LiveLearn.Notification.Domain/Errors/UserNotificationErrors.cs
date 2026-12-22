using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Domain.Errors;

public static class UserNotificationErrors
{
    private static readonly string _prefix = nameof(UserNotificationErrors);

    // Also the answer for another user's notification, so its existence isn't revealed.
    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Notification was not found");
}
