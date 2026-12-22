namespace LiveLearn.Notification.Application.Services;


// Course titles from Notification's own projection of Catalog's events.
public interface ICourseTitleLookup
{
    // Null when no title event has arrived yet.
    Task<string?> GetTitleAsync(Guid courseId, CancellationToken ct);
}
