using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Queries;


// Rendition null means the master playlist. The ticket is the only credential: hls.js fetches playlists by plain URL.
public sealed record GetPlaylistQuery(Guid VideoId, string? Rendition, string WatchTicket) : IQuery<string>;
