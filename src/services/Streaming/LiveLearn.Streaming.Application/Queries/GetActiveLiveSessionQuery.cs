using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;

namespace LiveLearn.Streaming.Application.Queries;


// WatchTicket is issued by Catalog after its own access checks; Streaming only verifies it.
public sealed record GetActiveLiveSessionQuery(Guid CourseId, string WatchTicket) : IQuery<ActiveLiveSessionDto>;
