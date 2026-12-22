namespace LiveLearn.Contracts.Identity;

// Published by Identity when a user is provisioned or edits their profile; lets other services keep a
// local copy of the user's name (e.g. Certificate's StudentName). Consumers ignore events older than the stored one.
public sealed record UserProfileChangedEvent(
    Guid UserId,
    string FirstName,
    string LastName,
    string DisplayName,
    DateTimeOffset OccurredOn
);
