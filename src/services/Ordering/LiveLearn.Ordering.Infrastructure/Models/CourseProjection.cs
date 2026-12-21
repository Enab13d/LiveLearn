using LiveLearn.Ordering.Domain.Enums;

namespace LiveLearn.Ordering.Infrastructure.Models;

// Local copy of a Catalog course (O9). Catalog events arrive in any order, so every apply is order-tolerant:
// status only moves forward (Archived is terminal); a price is taken only if its PriceVersion is higher, a
// title only if newer than TitleUpdatedAt.
// Ownership never changes in Catalog, so OwnerId is simply set.
public sealed class CourseProjection
{
    public Guid CourseId { get; private set; }

    // Null until CoursePublishedEvent arrives.
    public Guid? OwnerId { get; private set; }

    public decimal? Price { get; private set; }

    // Catalog's PriceVersion of Price. Lets an older price delivered late be ignored. Null until a price arrives.
    public long? PriceVersion { get; private set; }

    // Only names the Stripe Checkout line items (RequestPayment); the frontend resolves titles from Catalog.
    public string? Title { get; private set; }

    // When Catalog last set Title — PublishedAt / OccurredOn of the event that carried it. Null until a title arrives.
    public DateTimeOffset? TitleUpdatedAt { get; private set; }

    public CourseStatus Status { get; private set; }

    private CourseProjection() { }

    public static CourseProjection Create(Guid courseId) => new() { CourseId = courseId, Status = CourseStatus.Unknown };

    public void ApplyPublished(Guid ownerId, string title, decimal price, long priceVersion, DateTimeOffset publishedAt)
    {
        OwnerId = ownerId;
        if (Status != CourseStatus.Archived) Status = CourseStatus.Published;
        ApplyPrice(price, priceVersion);
        ApplyTitle(title, publishedAt);
    }

    public void ApplyPrice(decimal price, long priceVersion)
    {
        if (priceVersion <= PriceVersion) return;

        Price = price;
        PriceVersion = priceVersion;
    }

    public void ApplyTitle(string title, DateTimeOffset updatedAt)
    {
        if (TitleUpdatedAt.HasValue && updatedAt <= TitleUpdatedAt.Value) return;

        Title = title;
        TitleUpdatedAt = updatedAt;
    }

    public void Archive() => Status = CourseStatus.Archived;
}
