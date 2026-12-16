using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// The ticket is the access decision: no lookup, so an invalid one never reveals whether the video exists.
internal sealed class JoinVideoProgressCommandHandler(IVideoProgressTicketValidator ticketValidator)
    : ICommandHandler<JoinVideoProgressCommand>
{
    public Task<Result> Handle(JoinVideoProgressCommand request, CancellationToken ct)
    {
        var ticketUserId = ticketValidator.Validate(request.Ticket, request.VideoId);

        return Task.FromResult(ticketUserId == request.UserId
            ? Result.Success()
            : Result.Failure(VideoErrors.InvalidProgressTicket));
    }
}
