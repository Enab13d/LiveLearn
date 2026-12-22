using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// The message reaches viewers (the sender too) through LiveChatMessagePosted, staged in the outbox with the append.
internal sealed class PostChatMessageCommandHandler(
    ILiveSessionRepository repository,
    TimeProvider timeProvider) : ICommandHandler<PostChatMessageCommand>
{
    public async Task<Result> Handle(PostChatMessageCommand request, CancellationToken ct)
    {
        var session = await repository.GetByIdAsync(request.SessionId, ct);
        if (session is null) return Result.Failure(LiveSessionErrors.NotFound);

        var message = session.PostMessage(request.SenderId, request.SenderName, request.Content, timeProvider.GetUtcNow());
        if (!message.IsSuccess) return Result.Failure(message.Errors);

        await repository.AppendChatMessageAsync(session, message.Value, ct);

        return Result.Success();
    }
}
