using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// MediaMTX asks before every RTMP publish and every new HLS reader session; like JoinVideoProgressCommand it changes
// nothing and only decides access. Path is MediaMTX's path
// ("live/{sessionId}"); Token is the stream key for a publish (OBS's "?token=") and the watch ticket for a read
// (hls.js's "Authorization: Bearer").
public sealed record AuthorizeLiveMediaCommand(string Action, string Protocol, string Path, string? Token) : ICommand;
