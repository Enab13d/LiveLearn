namespace LiveLearn.Certificate.Infrastructure.Models;


// Local copy of an Identity user's name, printed on certificates (first + last name, not the editable DisplayName).
// Identity events arrive in any order, so a name is taken only if newer than UpdatedAt.
public sealed class UserProjection
{
    public Guid UserId { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    // OccurredOn of the UserProfileChangedEvent that set the name.
    public DateTimeOffset UpdatedAt { get; private set; }

    private UserProjection() { }

    public static UserProjection Create(Guid userId, string firstName, string lastName, DateTimeOffset updatedAt) =>
        new() { UserId = userId, FirstName = firstName, LastName = lastName, UpdatedAt = updatedAt };

    public void ApplyName(string firstName, string lastName, DateTimeOffset updatedAt)
    {
        if (updatedAt <= UpdatedAt) return;

        FirstName = firstName;
        LastName = lastName;
        UpdatedAt = updatedAt;
    }
}
