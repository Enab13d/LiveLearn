namespace LiveLearn.Certificate.Infrastructure.Models;


// Local copy of a Catalog course title, printed on certificates. Catalog events arrive in any order, so a title
// is taken only if newer than TitleUpdatedAt.
public sealed class CourseProjection
{
    public Guid CourseId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    // When Catalog last set Title: PublishedAt / OccurredOn of the event that carried it.
    public DateTimeOffset TitleUpdatedAt { get; private set; }

    private CourseProjection() { }

    public static CourseProjection Create(Guid courseId, string title, DateTimeOffset updatedAt) =>
        new() { CourseId = courseId, Title = title, TitleUpdatedAt = updatedAt };

    public void ApplyTitle(string title, DateTimeOffset updatedAt)
    {
        if (updatedAt <= TitleUpdatedAt) return;

        Title = title;
        TitleUpdatedAt = updatedAt;
    }
}
