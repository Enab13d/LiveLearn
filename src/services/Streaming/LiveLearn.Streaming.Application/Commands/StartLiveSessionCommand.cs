using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;

namespace LiveLearn.Streaming.Application.Commands;


// HostTicket is issued by Catalog to the course owner only; Streaming only verifies it.
public sealed record StartLiveSessionCommand(string HostTicket, string Title) : ICommand<StartedLiveSessionDto>;
