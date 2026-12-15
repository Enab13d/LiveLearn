using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;

namespace LiveLearn.Streaming.Application.Queries;


// WatchTicket is issued by Catalog after its own access checks; Streaming only verifies it (US-CA04).
public sealed record GetStreamUrlQuery(Guid VideoId, string WatchTicket) : IQuery<StreamUrlDto>;
