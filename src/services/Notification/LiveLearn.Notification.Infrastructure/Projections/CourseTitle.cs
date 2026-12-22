namespace LiveLearn.Notification.Infrastructure.Projections;


// A course's current title, for notification texts. Catalog's title events carry no version, so they're ordered by
// time (as Ordering's title projection is).
internal sealed class CourseTitle
{
    public Guid CourseId { get; set; }

    public string Title { get; set; } = null!;

    // When Catalog set this title; an event that isn't newer is ignored.
    public DateTimeOffset TitleSetAt { get; set; }
}
