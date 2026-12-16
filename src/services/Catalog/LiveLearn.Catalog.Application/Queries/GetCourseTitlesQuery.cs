using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Queries;


// Names the courses of cart and order rows (Ordering keeps only ids, O6). Archived courses are included,
// so old orders keep their titles; drafts are not, since nobody can have bought one. Unknown ids are skipped.
public sealed record GetCourseTitlesQuery(IReadOnlyList<Guid> Ids) : IQuery<IReadOnlyList<CourseTitleDto>>;
