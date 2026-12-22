using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// A missing session and an invalid ticket give the same error, so a bad ticket never reveals whether the session exists.
internal sealed class JoinLiveSessionCommandHandler(
    ILiveSessionRepository repository,
    ILiveTicketValidator ticketValidator) : ICommandHandler<JoinLiveSessionCommand, IReadOnlyList<ChatMessageDto>>
{
    public async Task<Result<IReadOnlyList<ChatMessageDto>>> Handle(JoinLiveSessionCommand request, CancellationToken ct)
    {
        var session = await repository.GetByIdAsync(request.SessionId, ct);
        if (session is null || ticketValidator.ValidateWatchTicket(request.WatchTicket, session.CourseId) != request.UserId)
            return Result<IReadOnlyList<ChatMessageDto>>.Failure(LiveSessionErrors.InvalidWatchTicket);

        if (session.Status != LiveSessionStatus.Live)
            return Result<IReadOnlyList<ChatMessageDto>>.Failure(LiveSessionErrors.NotLive);

        return session.Chat.Select(ChatMessageDto.From).ToList();
    }
}
