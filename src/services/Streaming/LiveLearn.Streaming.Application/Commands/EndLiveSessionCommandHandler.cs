using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// Host only. Ending an ended session succeeds without a write, so a repeated end publishes nothing.
internal sealed class EndLiveSessionCommandHandler(
    ICurrentUser currentUser,
    ILiveSessionRepository repository,
    TimeProvider timeProvider) : ICommandHandler<EndLiveSessionCommand>
{
    public async Task<Result> Handle(EndLiveSessionCommand request, CancellationToken ct)
    {
        var session = await repository.GetByIdAsync(request.SessionId, ct);
        if (session is null) return Result.Failure(LiveSessionErrors.NotFound);

        if (session.HostId != currentUser.UserId) return Result.Failure(LiveSessionErrors.NotHost);

        if (session.Status == LiveSessionStatus.Ended) return Result.Success();

        // End raises LiveStreamEndedDomainEvent; its handler stages the integration event in the outbox,
        // committed with this update.
        session.End(timeProvider.GetUtcNow());
        await repository.UpdateStatusAsync(session, ct);

        return Result.Success();
    }
}
