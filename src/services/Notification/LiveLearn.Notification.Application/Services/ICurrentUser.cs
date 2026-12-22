namespace LiveLearn.Notification.Application.Services;


// The caller of the current HTTP request. Not available in message consumers.
public interface ICurrentUser
{
    // Guid.Empty for anonymous callers.
    public Guid UserId { get; }

    // Admins also see the notifications stored for the Admins audience.
    public bool IsAdmin { get; }
}
