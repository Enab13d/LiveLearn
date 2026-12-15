using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by the transcoding worker once every HLS file is uploaded.
public sealed record CompleteTranscodingCommand(Guid VideoId, string HlsKeyPrefix, TimeSpan Duration, long FileSizeBytes) : ICommand;
