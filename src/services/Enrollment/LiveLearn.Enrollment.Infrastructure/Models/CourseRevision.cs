namespace LiveLearn.Enrollment.Infrastructure.Models;

// Latest Catalog revision applied to the structure projection — revisions are applied strictly in
// order, so every revision 1..Revision is applied. Enrollments snapshot at Revision.
// OwnerId, Price and IsArchived are the facts free enrollment checks. A null Price (rows projected
// before these columns existed) counts as "not free".
public sealed class CourseRevision
{
    public Guid CourseId { get; set; }
    public long Revision { get; set; }
    public Guid OwnerId { get; set; }
    public decimal? Price { get; set; }
    // Catalog's PriceVersion of Price; a price change with a version not higher is stale.
    public long? PriceVersion { get; set; }
    public bool IsArchived { get; set; }
}
