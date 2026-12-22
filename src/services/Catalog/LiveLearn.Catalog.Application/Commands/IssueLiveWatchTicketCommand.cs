using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Commands;

public sealed record IssueLiveWatchTicketCommand(Guid CourseId) : ICommand<LiveTicketDto>;
