namespace LiveLearn.Streaming.Application.Services;


// The caller of the current HTTP request. Not available in message consumers.
public interface ICurrentUser
{
    // Guid.Empty for anonymous callers.
    public Guid UserId { get; }
}
