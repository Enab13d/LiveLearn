namespace LiveLearn.Payment.Application.Services;


// The caller of the current HTTP request. Not available in message consumers —
// commands sent from consumers carry the user id explicitly.
public interface ICurrentUser
{
    // Guid.Empty for anonymous callers.
    public Guid UserId { get; }

    // Null when the token has no such claim.
    public string? Email { get; }

    // The full name ("name" claim); null when the token has none (e.g. a user without first / last name).
    public string? Name { get; }
}
